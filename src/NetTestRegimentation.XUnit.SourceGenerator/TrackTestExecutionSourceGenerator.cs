// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace NetTestRegimentation.XUnit.SourceGenerator
{
    /// <summary>
    /// Generates xUnit assembly fixture registration when ITrackTestExecution is used.
    /// </summary>
    [Generator(LanguageNames.CSharp)]
    public sealed class TrackTestExecutionSourceGenerator : IIncrementalGenerator
    {
        private const string InterfaceMetadataName = "NetTestRegimentation.XUnit.Logging.ITrackTestExecution";
        private const string FixtureMetadataName = "NetTestRegimentation.XUnit.Logging.TestLifecycleFixture";

        /// <inheritdoc/>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            var hasTrackedExecution = context.CompilationProvider.Select(static (compilation, cancellationToken) =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                var interfaceSymbol = compilation.GetTypeByMetadataName(InterfaceMetadataName);
                if (interfaceSymbol == null)
                {
                    return false;
                }

                return GetAllTypes(compilation.Assembly.GlobalNamespace)
                    .Any(type => type.AllInterfaces.Any(interfaceType =>
                        SymbolEqualityComparer.Default.Equals(interfaceType, interfaceSymbol)));
            });

            context.RegisterSourceOutput(hasTrackedExecution, static (productionContext, shouldGenerate) =>
            {
                if (!shouldGenerate)
                {
                    return;
                }

                const string source = "[assembly: global::Xunit.AssemblyFixture(typeof(global::" + FixtureMetadataName + "))]\n";

                productionContext.AddSource("TrackTestExecution.AssemblyInfo.g.cs", source);
            });
        }

        private static IEnumerable<INamedTypeSymbol> GetAllTypes(INamespaceSymbol namespaceSymbol)
        {
            foreach (var type in namespaceSymbol.GetTypeMembers())
            {
                yield return type;

                foreach (var nestedType in GetNestedTypes(type))
                {
                    yield return nestedType;
                }
            }

            foreach (var nestedNamespace in namespaceSymbol.GetNamespaceMembers())
            {
                foreach (var type in GetAllTypes(nestedNamespace))
                {
                    yield return type;
                }
            }
        }

        private static IEnumerable<INamedTypeSymbol> GetNestedTypes(INamedTypeSymbol type)
        {
            foreach (var nestedType in type.GetTypeMembers())
            {
                yield return nestedType;

                foreach (var childType in GetNestedTypes(nestedType))
                {
                    yield return childType;
                }
            }
        }
    }
}
