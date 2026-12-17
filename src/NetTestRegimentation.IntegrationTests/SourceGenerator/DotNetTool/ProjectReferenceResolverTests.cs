// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using NetTestRegimentation.SourceGenerator.DotNetTool.MSBuild;
using NetTestRegimentation.SourceGenerator.DotNetTool.SourceGenerator;
using Xunit;

namespace NetTestRegimentation.IntegrationTests.SourceGenerator.DotNetTool
{
    /// <summary>
    /// Tests resolution of transitive project references.
    /// </summary>
    public static class ProjectReferenceResolverTests
    {
        /// <summary>
        /// A transitive-only project is supplied to the generator even when absent from the test compilation.
        /// </summary>
        /// <returns>A task representing the test.</returns>
        [Fact]
        public static async Task GeneratesForTransitiveProjectAsync()
        {
            using var workspace = new AdhocWorkspace();
            var test = workspace.AddProject("Example.UnitTests", LanguageNames.CSharp);
            var direct = workspace.AddProject("Direct.Project", LanguageNames.CSharp);
            var transitive = workspace.AddProject("Transitive.Project", LanguageNames.CSharp);
            var unrelated = workspace.AddProject("Unrelated.Project", LanguageNames.CSharp);
            var coreReference = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);
            var solution = workspace.CurrentSolution
                .AddMetadataReference(test.Id, coreReference)
                .AddMetadataReference(test.Id, MetadataReference.CreateFromFile(typeof(Enumerable).Assembly.Location))
                .AddMetadataReference(direct.Id, coreReference)
                .AddMetadataReference(transitive.Id, coreReference)
                .AddMetadataReference(unrelated.Id, coreReference)
                .AddProjectReference(test.Id, new ProjectReference(direct.Id))
                .AddProjectReference(direct.Id, new ProjectReference(transitive.Id))
                .AddDocument(DocumentId.CreateNewId(test.Id), "Test.cs", SourceText.From("public class TestClass { }"))
                .AddDocument(DocumentId.CreateNewId(direct.Id), "Direct.cs", SourceText.From("namespace Direct { public class DirectType { } }"))
                .AddDocument(DocumentId.CreateNewId(transitive.Id), "Transitive.cs", SourceText.From("namespace Transitive { public class TransitiveType { } }"))
                .AddDocument(DocumentId.CreateNewId(unrelated.Id), "Unrelated.cs", SourceText.From("namespace Unrelated { public class UnrelatedType { } }"));
            var testProject = solution.GetProject(test.Id)!;
            var compilation = (await testProject.GetCompilationAsync(TestContext.Current.CancellationToken))!;
            Assert.DoesNotContain(compilation.References, reference => compilation.GetAssemblyOrModuleSymbol(reference)?.Name == "Transitive.Project");

            var (generationCompilation, options) = await ProjectReferenceResolver.ResolveAsync(testProject, compilation, TestContext.Current.CancellationToken);
            Assert.True(options.GlobalOptions.TryGetValue("build_property.nettestregimentation_projectreferences", out var references));
            Assert.Contains("Direct.Project", references.Split(','));
            Assert.Contains("Transitive.Project", references.Split(','));
            Assert.DoesNotContain("Unrelated.Project", references.Split(','));
            var driver = CSharpGeneratorDriver.Create(
                generators: [new TestProjectSourceGenerator().AsSourceGenerator()],
                optionsProvider: options);
            var result = driver.RunGenerators(generationCompilation, TestContext.Current.CancellationToken).GetRunResult();

            Assert.Empty(result.Diagnostics);
            Assert.Equal(2, result.GeneratedTrees.Length);
            var generated = string.Join("\n", result.GeneratedTrees.Select(tree => tree.GetText(TestContext.Current.CancellationToken).ToString()));
            Assert.Contains("class DirectTypeTests", generated, StringComparison.Ordinal);
            Assert.Contains("class TransitiveTypeTests", generated, StringComparison.Ordinal);
            Assert.DoesNotContain("class UnrelatedTypeTests", generated, StringComparison.Ordinal);
        }
    }
}
