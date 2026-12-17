// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using NetTestRegimentation.SourceGenerator.DotNetTool.SourceGenerator;

namespace NetTestRegimentation.SourceGenerator.DotNetTool.MSBuild
{
    internal static class ProjectReferenceResolver
    {
        internal static async Task<(Compilation Compilation, InMemoryAnalyzerConfigOptionsProvider Options)> ResolveAsync(
            Project project,
            Compilation compilation,
            CancellationToken cancellationToken)
        {
            var solution = project.Solution;
            var referencedProjects = solution.GetProjectDependencyGraph()
                .GetProjectsThatThisProjectTransitivelyDependsOn(project.Id)
                .Select(id => solution.GetProject(id)
                    ?? throw new InvalidOperationException($"Unable to resolve project reference {id}."))
                .ToArray();
            var assemblyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var reference in compilation.References)
            {
                if (compilation.GetAssemblyOrModuleSymbol(reference) is IAssemblySymbol assembly)
                {
                    assemblyNames.Add(assembly.Name);
                }
            }

            foreach (var referencedProject in referencedProjects)
            {
                var assemblyName = referencedProject.AssemblyName
                    ?? throw new InvalidOperationException($"Project {referencedProject.Name} does not have an assembly name.");
                if (assemblyNames.Add(assemblyName))
                {
                    var referencedCompilation = await referencedProject.GetCompilationAsync(cancellationToken).ConfigureAwait(false)
                        ?? throw new InvalidOperationException($"Unable to compile project reference {referencedProject.Name}.");
                    compilation = compilation.AddReferences(referencedCompilation.ToMetadataReference());
                }
            }

            var options = new InMemoryAnalyzerConfigOptions();
            options.Add(
                "build_property.nettestregimentation_projectreferences",
                string.Join(",", referencedProjects.Select(referencedProject => referencedProject.AssemblyName)));
            return (compilation, new InMemoryAnalyzerConfigOptionsProvider(options));
        }
    }
}
