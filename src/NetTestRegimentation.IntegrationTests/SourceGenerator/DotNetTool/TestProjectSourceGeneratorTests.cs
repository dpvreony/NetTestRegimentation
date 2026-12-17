// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetTestRegimentation.SourceGenerator.DotNetTool.SourceGenerator;
using Xunit;

namespace NetTestRegimentation.IntegrationTests.SourceGenerator.DotNetTool
{
    /// <summary>
    /// Tests project-reference filtering in the source generator.
    /// </summary>
    public static class TestProjectSourceGeneratorTests
    {
        /// <summary>
        /// Only public, non-abstract classes from selected project assemblies are generated.
        /// </summary>
        [Fact]
        public static void GeneratesOnlyForProjectReferenceAssemblies()
        {
            var coreReference = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);
            var projectReference = CSharpCompilation.Create(
                "Custom.Assembly.Name",
                [CSharpSyntaxTree.ParseText("namespace External.Library { public class Target { } internal class Hidden { } public abstract class AbstractTarget { } }", cancellationToken: TestContext.Current.CancellationToken)],
                [coreReference],
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).ToMetadataReference();
            var secondProjectReference = CSharpCompilation.Create(
                "Second.Assembly",
                [CSharpSyntaxTree.ParseText("namespace Second { public class OtherTarget { } }", cancellationToken: TestContext.Current.CancellationToken)],
                [coreReference],
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).ToMetadataReference();
            var packageReference = CSharpCompilation.Create(
                "Package.Dependency",
                [CSharpSyntaxTree.ParseText("namespace Package.Dependency { public class PackageType { } }", cancellationToken: TestContext.Current.CancellationToken)],
                [coreReference],
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).ToMetadataReference();
            var compilation = CSharpCompilation.Create(
                "MyProduct.UnitTests",
                [CSharpSyntaxTree.ParseText("public class TestClass { }", cancellationToken: TestContext.Current.CancellationToken)],
                [coreReference, projectReference, secondProjectReference, packageReference],
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var options = new InMemoryAnalyzerConfigOptions();
            options.Add("build_property.nettestregimentation_projectreferences", "Custom.Assembly.Name, Second.Assembly");
            var driver = CSharpGeneratorDriver.Create(
                generators: [new TestProjectSourceGenerator().AsSourceGenerator()],
                optionsProvider: new InMemoryAnalyzerConfigOptionsProvider(options));

            var result = driver.RunGenerators(compilation, TestContext.Current.CancellationToken).GetRunResult();

            Assert.Empty(result.Diagnostics);
            Assert.Equal(2, result.GeneratedTrees.Length);
            var generated = string.Join("\n", result.GeneratedTrees.Select(tree => tree.GetText(TestContext.Current.CancellationToken).ToString()));
            Assert.Contains("namespace MyProduct.UnitTests.External.Library", generated, StringComparison.Ordinal);
            Assert.Contains("class TargetTests", generated, StringComparison.Ordinal);
            Assert.Contains("class OtherTargetTests", generated, StringComparison.Ordinal);
            Assert.DoesNotContain("PackageTypeTests", generated, StringComparison.Ordinal);
            Assert.DoesNotContain("HiddenTests", generated, StringComparison.Ordinal);
            Assert.DoesNotContain("AbstractTargetTests", generated, StringComparison.Ordinal);
        }

        /// <summary>
        /// No source is generated when the test project has no project references.
        /// </summary>
        [Fact]
        public static void DoesNotGenerateForPackageReferencesOnly()
        {
            var coreReference = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);
            var packageReference = CSharpCompilation.Create(
                "Package.Dependency",
                [CSharpSyntaxTree.ParseText("namespace Package.Dependency { public class PackageType { } }", cancellationToken: TestContext.Current.CancellationToken)],
                [coreReference],
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)).ToMetadataReference();
            var compilation = CSharpCompilation.Create(
                "MyProduct.UnitTests",
                [CSharpSyntaxTree.ParseText("public class TestClass { }", cancellationToken: TestContext.Current.CancellationToken)],
                [coreReference, packageReference],
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var options = new InMemoryAnalyzerConfigOptions();
            options.Add("build_property.nettestregimentation_projectreferences", string.Empty);
            var driver = CSharpGeneratorDriver.Create(
                generators: [new TestProjectSourceGenerator().AsSourceGenerator()],
                optionsProvider: new InMemoryAnalyzerConfigOptionsProvider(options));

            var result = driver.RunGenerators(compilation, TestContext.Current.CancellationToken).GetRunResult();

            Assert.Empty(result.Diagnostics);
            Assert.Empty(result.GeneratedTrees);
        }
    }
}
