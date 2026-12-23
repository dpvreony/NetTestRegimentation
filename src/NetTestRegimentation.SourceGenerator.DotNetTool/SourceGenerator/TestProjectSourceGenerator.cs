// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Whipstaff.Runtime.Extensions;

namespace NetTestRegimentation.SourceGenerator.DotNetTool.SourceGenerator
{
    /// <summary>
    /// Source generator that generates code for a test project.
    /// </summary>
    public sealed class TestProjectSourceGenerator : IIncrementalGenerator
    {
        /// <inheritdoc/>
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            var classSymbols = context.CompilationProvider
                .Combine(context.AnalyzerConfigOptionsProvider)
                .SelectMany(static (input, token) =>
                {
                    var compilation = input.Left;
                    if (!input.Right.GlobalOptions.TryGetValue("build_property.nettestregimentation_projectreferences", out var references))
                    {
                        throw new InvalidOperationException("Project reference assembly names were not supplied to the generator.");
                    }

                    var projectAssemblyNames = references
                        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

                    return compilation.References
                        .Select(r => compilation.GetAssemblyOrModuleSymbol(r))
                        .OfType<IAssemblySymbol>()
                        .Where(assembly => IsDesiredAssembly(assembly, projectAssemblyNames))
                        .SelectMany(static assembly => GetAllTypes(assembly.GlobalNamespace))
                        .Where(static type => IsDesiredType(type));
                })
                .Combine(context.ParseOptionsProvider)
                .Combine(context.CompilationProvider)
                .Select(static (tuple1, _) => (
                        NamedTypeSymbol: tuple1.Left.Left,
                        ParseOptions: tuple1.Left.Right,
                        Compilation: tuple1.Right));

            context.RegisterSourceOutput(
                classSymbols,
                static (productionContext, tuple) => DoGeneration(
                    productionContext,
                    tuple.NamedTypeSymbol,
                    tuple.ParseOptions,
                    tuple.Compilation));
        }

        private static string GetFullyQualifiedPropertySignature(INamedTypeSymbol namedTypeSymbol, IPropertySymbol property)
        {
            // Properties themselves do not take parameters except for indexers.
            // In Roslyn an indexer is represented as an IPropertySymbol and any
            // indexer parameter types are available on IPropertySymbol.Parameters.
            // We include those types here so generated XML documentation can
            // uniquely identify indexers like MyType.this[int,string].
            var paramList = string.Join(", ", property.Parameters
                .Select(p => p.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));

            return string.IsNullOrEmpty(paramList)
                ? $"{namedTypeSymbol.ToDisplayString()}.{property.Name}"
                : $"{namedTypeSymbol.ToDisplayString()}.{property.Name}[{paramList}]";
        }

        private static bool IsDesiredAssembly(IAssemblySymbol assembly, ImmutableHashSet<string> projectAssemblyNames)
        {
            return projectAssemblyNames.Contains(assembly.Name);
        }

        private static bool IsDesiredType(INamedTypeSymbol type)
        {
            return type.TypeKind == TypeKind.Class && type is
            {
                IsAbstract: false,
                DeclaredAccessibility: Accessibility.Public
            };
        }

        private static IEnumerable<INamedTypeSymbol> GetAllTypes(INamespaceSymbol @namespace)
        {
            foreach (var type in @namespace.GetTypeMembers())
            {
                yield return type;
            }

            foreach (var ns in @namespace.GetNamespaceMembers())
            {
                foreach (var type in GetAllTypes(ns))
                {
                    yield return type;
                }
            }
        }

        private static string GetSafeFileName(INamedTypeSymbol symbol)
        {
            var name = symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            name = name.Replace("global::", string.Empty, StringComparison.Ordinal);

            // Remove or replace other invalid filename characters
            var invalidChars = System.IO.Path.GetInvalidFileNameChars();
            foreach (var c in invalidChars)
            {
                name = name.Replace(c, '_');
            }

            name = name.Replace('.', Path.DirectorySeparatorChar);

            // invalid file characters that are not caught by Path.GetInvalidFileNameChars()
            // happens on linux
            name = name.Replace('<', '_');
            name = name.Replace('>', '_');

            return name;
        }

        private static string GetFullyQualifiedMemberSignature(INamedTypeSymbol namedTypeSymbol, IMethodSymbol method)
        {
            var genericTypeParams = method.TypeParameters.Length > 0
                ? "<" + string.Join(",", method.TypeParameters.Select(tp => tp.Name)) + ">"
                : string.Empty;

            var paramList = string.Join(", ", method.Parameters
                .Select(p => p.Type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));

            if (method.MethodKind == MethodKind.Constructor)
            {
                return string.IsNullOrEmpty(paramList)
                    ? $"{namedTypeSymbol.ToDisplayString()}()"
                    : $"{namedTypeSymbol.ToDisplayString()}({paramList})";
            }

            return string.IsNullOrEmpty(paramList)
                ? $"{namedTypeSymbol.ToDisplayString()}.{method.Name}{genericTypeParams}()"
                : $"{namedTypeSymbol.ToDisplayString()}.{method.Name}{genericTypeParams}({paramList})";
        }

        private static void DoGeneration(
            SourceProductionContext productionContext,
            INamedTypeSymbol namedTypeSymbol,
            ParseOptions parseOptions,
            Compilation compilation)
        {
            var rootNamespace = compilation.Assembly.Name;
            var prefix = rootNamespace.Remove(".UnitTests", StringComparison.Ordinal);
            var sourceNamespace = namedTypeSymbol.ContainingNamespace.IsGlobalNamespace
                ? string.Empty
                : namedTypeSymbol.ContainingNamespace.ToDisplayString();
            var subNamespace = sourceNamespace == prefix
                ? string.Empty
                : sourceNamespace.StartsWith(prefix + ".", StringComparison.Ordinal)
                    ? sourceNamespace[prefix.Length..]
                    : string.IsNullOrEmpty(sourceNamespace) ? string.Empty : "." + sourceNamespace;
            var testNamespace = $"{rootNamespace}{subNamespace}";

            var namespaceDeclaration = SyntaxFactory.NamespaceDeclaration(SyntaxFactory.IdentifierName(testNamespace));

            // class level
            var classNameIdentifier = $"{namedTypeSymbol.Name}Tests";
            var modifiers = SyntaxFactory.TokenList(
                SyntaxFactory.Token(SyntaxKind.PublicKeyword),
                SyntaxFactory.Token(SyntaxKind.StaticKeyword),
                SyntaxFactory.Token(SyntaxKind.PartialKeyword));

            var comments = new[]
            {
                SyntaxFactory.Comment("///<summary>"),
                SyntaxFactory.Comment($"/// Unit Tests for the class <see cref=\"{namedTypeSymbol.ToDisplayString()}\" />."),
                SyntaxFactory.Comment("///<summary>")
            };

            var classDeclaration = SyntaxFactory.ClassDeclaration(classNameIdentifier)
                .WithModifiers(modifiers)
                .WithLeadingTrivia(comments);

            var testSourcesNamespace = $"{rootNamespace}.TestSources{subNamespace}";
            classDeclaration = AddConstructorTests(
                classDeclaration,
                namedTypeSymbol,
                testSourcesNamespace);

            classDeclaration = AddMethodTests(
                classDeclaration,
                namedTypeSymbol);

            classDeclaration = AddPropertyTests(
                classDeclaration,
                namedTypeSymbol);

            namespaceDeclaration = namespaceDeclaration.AddMembers(classDeclaration);

            var cu = SyntaxFactory.CompilationUnit()
                .AddMembers(namespaceDeclaration)
                .NormalizeWhitespace();

            var sourceText = SyntaxFactory.SyntaxTree(
                    cu,
                    parseOptions,
                    encoding: Encoding.UTF8)
                .GetText();

            var safeFileName = GetSafeFileName(namedTypeSymbol);
            var hintName = $"{safeFileName}.g.cs";

            productionContext.AddSource(
                hintName,
                sourceText);
        }

        private static ClassDeclarationSyntax AddLoggingCapableConstructor(ClassDeclarationSyntax classDeclaration, INamedTypeSymbol namedTypeSymbol)
        {
            var attributeLists = SyntaxFactory.List<AttributeListSyntax>();
            var modifiers = SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword));
            var identifier = SyntaxFactory.Identifier(classDeclaration.Identifier.Text);

            var parameters = new List<ParameterSyntax>
            {
                SyntaxFactory.Parameter(SyntaxFactory.Identifier("output"))
                    .WithType(SyntaxFactory.ParseTypeName("global::Xunit.Abstractions.ITestOutputHelper"))
            };
            var separatedParameters = SyntaxFactory.SeparatedList(parameters);

            var parameterList = SyntaxFactory.ParameterList(separatedParameters);
            var initializer = SyntaxFactory.ConstructorInitializer(SyntaxKind.BaseConstructorInitializer)
                .WithArgumentList(SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Argument(SyntaxFactory.IdentifierName("output")))));
            var body = SyntaxFactory.Block();

            var loggingConstructor = SyntaxFactory.ConstructorDeclaration(
                attributeLists,
                modifiers,
                identifier,
                parameterList,
                initializer,
                body);

            return classDeclaration.AddMembers(loggingConstructor);
        }

        private static ClassDeclarationSyntax AddPropertyTests(
            ClassDeclarationSyntax classDeclaration,
            INamedTypeSymbol namedTypeSymbol)
        {
            // TODO: remove properties and events
            var methods = namedTypeSymbol.GetMembers()
                .Where(static c => c is
                                   {
                                       Kind: SymbolKind.Property,
                                       DeclaredAccessibility: Accessibility.Public
                                   }

                                   && !c.Name.Equals(".ctor", StringComparison.Ordinal));

            foreach (var method in methods)
            {
                // Build a property-specific signature for XML documentation (handles indexers)
                var propertySymbol = (IPropertySymbol)method;

                var propertySignature = GetFullyQualifiedPropertySignature(namedTypeSymbol, propertySymbol);

                var constructors = GetMemberTestConstructors(namedTypeSymbol, propertySymbol.IsStatic);
                foreach (var constructor in constructors)
                {
                    var constructorIdentifier = GetMemberTestClassIdentifier(
                        $"{method.Name}Property",
                        constructor,
                        constructors.Length > 1);
                    var modifiers = SyntaxFactory.TokenList(
                        SyntaxFactory.Token(SyntaxKind.PublicKeyword),
                        SyntaxFactory.Token(SyntaxKind.SealedKeyword),
                        SyntaxFactory.Token(SyntaxKind.PartialKeyword));
                    var comments = new[]
                    {
                        SyntaxFactory.Comment("///<summary>"),
                        SyntaxFactory.Comment($"/// Unit Tests for the property <see cref=\"{propertySignature}\" />."),
                        SyntaxFactory.Comment("///<summary>")
                    };

                    var ctorDeclaration = SyntaxFactory.ClassDeclaration(constructorIdentifier)
                        .WithModifiers(modifiers)
                        .WithLeadingTrivia(comments);
                    ctorDeclaration = AddMemberTestBase(
                        ctorDeclaration,
                        constructor);
                    ctorDeclaration = AddLoggingCapableConstructor(
                        ctorDeclaration,
                        namedTypeSymbol);

                    classDeclaration = classDeclaration.AddMembers(ctorDeclaration);
                }
            }

            return classDeclaration;
        }

        private static bool IsWpfUiElement(INamedTypeSymbol namedTypeSymbol)
        {
            INamedTypeSymbol? type = namedTypeSymbol;
            while (type != null)
            {
                if (type.MetadataName == "UIElement"
                    && type.ContainingType == null
                    && type.ContainingNamespace.ToDisplayString() == "System.Windows"
                    && type.ContainingAssembly.Name == "PresentationCore")
                {
                    return true;
                }

                type = type.BaseType;
            }

            return false;
        }

        private static string GetTypeIdentifierName(ITypeSymbol type)
        {
            if (type is IArrayTypeSymbol arrayType)
            {
                return GetTypeIdentifierName(arrayType.ElementType) + "Array";
            }

            if (type is INamedTypeSymbol namedType)
            {
                var name = namedType.Name;
                var parts = name.Split('`');
                if (parts.Length > 1)
                {
                    name = parts[0];
                }

                // If the named type has concrete type arguments, use them.
                if (namedType.TypeArguments.Length > 0)
                {
                    var args = namedType.TypeArguments.Select(GetTypeIdentifierName).ToArray();
                    var joined = string.Join("And", args);
                    return $"{name}Of{joined}";
                }

                // If the type is generic but open (no type arguments available), use the type parameter names.
                if (namedType.Arity > 0 && namedType.TypeParameters.Length > 0)
                {
                    var args = namedType.TypeParameters.Select(tp => tp.Name).ToArray();
                    var joined = string.Join("And", args);
                    return $"{name}Of{joined}";
                }

                return name;
            }

            if (type is ITypeParameterSymbol typeParam)
            {
                return typeParam.Name;
            }

            return type.Name ?? type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        }

        private static ClassDeclarationSyntax AddMethodTests(
            ClassDeclarationSyntax classDeclaration,
            INamedTypeSymbol namedTypeSymbol)
        {
            // TODO: remove properties and events
            var methods = namedTypeSymbol.GetMembers()
                .Where(static c => c is
                {
                    Kind: SymbolKind.Method,
                    DeclaredAccessibility: Accessibility.Public
                }

                && !c.Name.Equals(".ctor", StringComparison.Ordinal));

            foreach (var method in methods)
            {
                var methodSymbol = (IMethodSymbol)method;
                if (methodSymbol.MethodKind != MethodKind.Ordinary)
                {
                    continue;
                }

                if (!methodSymbol.CanBeReferencedByName)
                {
                    continue;
                }

                if (methodSymbol.OverriddenMethod != null && methodSymbol.OverriddenMethod.ContainingType.SpecialType == SpecialType.System_Object)
                {
                    // Ignore methods defined on System.Object (e.g. ToString, GetHashCode)
                    // unless they are overridden in the derived type. Overridden methods will
                    // have a different ContainingType, so only filter out members whose
                    // containing type is System.Object.
                    continue;
                }

                // Include method generic type parameter list (if any) and the parameter types in the summary
                var methodSignature = GetFullyQualifiedMemberSignature(namedTypeSymbol, methodSymbol);

                var constructors = GetMemberTestConstructors(namedTypeSymbol, methodSymbol.IsStatic);
                foreach (var constructor in constructors)
                {
                    var constructorIdentifier = GetMemberTestClassIdentifier(
                        $"{method.Name}Method",
                        constructor,
                        constructors.Length > 1);
                    var comments = new[]
                    {
                        SyntaxFactory.Comment("///<summary>"),
                        SyntaxFactory.Comment($"/// Unit Tests for the method <see cref=\"{methodSignature}\" />."),
                        SyntaxFactory.Comment("///<summary>")
                    };

                    var modifiers = SyntaxFactory.TokenList(
                        SyntaxFactory.Token(SyntaxKind.PublicKeyword),
                        SyntaxFactory.Token(SyntaxKind.SealedKeyword),
                        SyntaxFactory.Token(SyntaxKind.PartialKeyword));
                    var ctorDeclaration = SyntaxFactory.ClassDeclaration(constructorIdentifier)
                        .WithModifiers(modifiers)
                        .WithLeadingTrivia(comments);
                    ctorDeclaration = AddMemberTestBase(
                        ctorDeclaration,
                        constructor);

                    ctorDeclaration = AddLoggingCapableConstructor(
                        ctorDeclaration,
                        namedTypeSymbol);

                    var parameters = methodSymbol.Parameters;
                    var nullableParameters = parameters.Where(p => p.Type.IsReferenceType)
                        .ToArray();

                    if (nullableParameters.Length > 0)
                    {
                        ctorDeclaration = AddThrowsNullReferenceExceptionTheoryDataClass(
                            ctorDeclaration,
                            namedTypeSymbol,
                            methodSymbol,
                            methodSignature,
                            nullableParameters);
                    }

                    classDeclaration = classDeclaration.AddMembers(ctorDeclaration);
                }
            }

            return classDeclaration;
        }

        private static IMethodSymbol?[] GetMemberTestConstructors(
            INamedTypeSymbol namedTypeSymbol,
            bool isStatic)
        {
            if (isStatic)
            {
                return new IMethodSymbol?[] { null };
            }

            var constructors = namedTypeSymbol.InstanceConstructors
                .Where(static c => c is
                {
                    DeclaredAccessibility: Accessibility.Public,
                    IsStatic: false
                })
                .ToArray();

            return constructors.Length > 0
                ? constructors.Select(static c => (IMethodSymbol?)c).ToArray()
                : new IMethodSymbol?[] { null };
        }

        private static string GetMemberTestClassIdentifier(
            string baseIdentifier,
            IMethodSymbol? constructor,
            bool hasMultipleConstructors)
        {
            return hasMultipleConstructors && constructor != null
                ? $"{baseIdentifier}For{GetConstructorMethodIdentifier(constructor.ContainingType, constructor)}"
                : baseIdentifier;
        }

        private static ClassDeclarationSyntax AddMemberTestBase(
            ClassDeclarationSyntax classDeclaration,
            IMethodSymbol? constructor)
        {
            var baseTypeName = constructor != null
                ? GetConstructorMethodIdentifier(constructor.ContainingType, constructor)
                : "global::NetTestRegimentation.XUnit.Logging.TestWithLoggingBase";
            var baseType = SyntaxFactory.SimpleBaseType(SyntaxFactory.ParseTypeName(baseTypeName));

            return classDeclaration.WithBaseList(
                SyntaxFactory.BaseList(SyntaxFactory.SingletonSeparatedList<BaseTypeSyntax>(baseType)));
        }

        private static string GetConstructorMethodIdentifier(
            INamedTypeSymbol namedTypeSymbol,
            IMethodSymbol constructor)
        {
            var genericArgsSuffix = namedTypeSymbol.Arity > 0
                ? "Of" + string.Join("And", Enumerable.Range(1, namedTypeSymbol.Arity).Select(i => $"T{i}"))
                : string.Empty;
            var paramNames = constructor.Parameters.Select(p => GetTypeIdentifierName(p.Type)).ToArray();
            var paramNamesSuffix = paramNames.Length > 0
                ? "With" + string.Join("_", paramNames)
                : string.Empty;

            return $"ConstructorMethod{genericArgsSuffix}{paramNamesSuffix}";
        }

        private static ClassDeclarationSyntax AddConstructorTests(
            ClassDeclarationSyntax classDeclaration,
            INamedTypeSymbol namedTypeSymbol,
            string testSourcesNamespace)
        {
            var constructors = namedTypeSymbol.InstanceConstructors
                .Where(static c => c is
                {
                    DeclaredAccessibility: Accessibility.Public,
                    IsStatic: false
                });

            foreach (var constructor in constructors)
            {
                classDeclaration = AddConstructorMethodTestClass(
                    classDeclaration,
                    namedTypeSymbol,
                    constructor,
                    testSourcesNamespace);
            }

            return classDeclaration;
        }

        private static ClassDeclarationSyntax AddConstructorMethodTestClass(
            ClassDeclarationSyntax classDeclaration,
            INamedTypeSymbol namedTypeSymbol,
            IMethodSymbol constructor,
            string testSourcesNamespace)
        {
            var parameters = constructor.Parameters;
            var nullableParameters = parameters.Where(p => p.Type.IsReferenceType)
                .ToArray();

            var constructorIdentifier = GetConstructorMethodIdentifier(namedTypeSymbol, constructor);
            var modifiers = SyntaxFactory.TokenList(
                SyntaxFactory.Token(SyntaxKind.PublicKeyword),
                SyntaxFactory.Token(SyntaxKind.PartialKeyword));

            var constructorSignature = GetFullyQualifiedMemberSignature(namedTypeSymbol, constructor);

            var comments = new[]
            {
                SyntaxFactory.Comment("///<summary>"),
                SyntaxFactory.Comment($"/// Unit Tests for the constructor <see cref=\"{constructorSignature}\" />."),
                SyntaxFactory.Comment("///<summary>")
            };

            var ctorDeclaration = SyntaxFactory.ClassDeclaration(constructorIdentifier)
                .WithModifiers(modifiers)
                .WithLeadingTrivia(comments);

            var baseTypes = new List<BaseTypeSyntax>
            {
                SyntaxFactory.SimpleBaseType(SyntaxFactory.IdentifierName("global::NetTestRegimentation.XUnit.Logging.TestWithLoggingBase"))
            };
            if (nullableParameters.Length > 0)
            {
                var nullableParametersList = string.Join(", ", nullableParameters.Select(p => p.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)));
                baseTypes.Add(
                    SyntaxFactory.SimpleBaseType(
                        SyntaxFactory.IdentifierName($"global::NetTestRegimentation.ITestMethodWithNullableParameters<{nullableParametersList}>")));
            }

            ctorDeclaration = ctorDeclaration.WithBaseList(
                SyntaxFactory.BaseList(SyntaxFactory.SeparatedList(baseTypes)));

            ctorDeclaration = AddLoggingCapableConstructor(
                ctorDeclaration,
                namedTypeSymbol);

            ctorDeclaration = GenerateGetClassInstanceMethod(
                ctorDeclaration,
                namedTypeSymbol,
                parameters);
            ctorDeclaration = GenerateGetValidParameterMethods(
                ctorDeclaration,
                namedTypeSymbol,
                constructor,
                parameters,
                testSourcesNamespace);
            ctorDeclaration = GenerateGetInstanceMethod(
                ctorDeclaration,
                namedTypeSymbol);

            if (nullableParameters.Length > 0)
            {
                ctorDeclaration = GenerateThrowsArgumentExceptionMethod(namedTypeSymbol, parameters, ctorDeclaration);
            }

            if (nullableParameters.Length > 0)
            {
                ctorDeclaration = AddThrowsNullReferenceExceptionTheoryDataClass(
                    ctorDeclaration,
                    namedTypeSymbol,
                    constructor,
                    constructorSignature,
                    nullableParameters);
            }

            classDeclaration = classDeclaration.AddMembers(ctorDeclaration);

            // TODO: add returns instance test
            // TODO: add null reference exception tests
            return classDeclaration;
        }

        private static ClassDeclarationSyntax GenerateThrowsArgumentExceptionMethod(
            INamedTypeSymbol namedTypeSymbol,
            ImmutableArray<IParameterSymbol> parameters,
            ClassDeclarationSyntax ctorDeclaration)
        {
            // Generate a theory method that forwards to EnsureThrowsArgumentNullException
            AttributeListSyntax theoryAttr = GetTheoryAttribute(namedTypeSymbol);

            // Build the ClassData attribute pointing to the generated TheoryData type.
            var rootNamespace = namedTypeSymbol.ContainingAssembly.Name;
            var containingNs = namedTypeSymbol.ContainingNamespace?.ToString() ?? string.Empty;
            var subSuffix = containingNs.StartsWith(rootNamespace, StringComparison.Ordinal)
                ? containingNs.Substring(rootNamespace.Length)
                : containingNs;

            var dataNamespace = rootNamespace + ".TheoryData" + subSuffix;
            var classDataTypeName = $"ThrowsArgumentNullExceptionTheoryData";

            var classDataAttr = SyntaxFactory.AttributeList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Attribute(
                            SyntaxFactory.ParseName("global::Xunit.ClassData"))
                        .WithArgumentList(
                            SyntaxFactory.AttributeArgumentList(
                                SyntaxFactory.SingletonSeparatedList(
                                    SyntaxFactory.AttributeArgument(
                                        SyntaxFactory.TypeOfExpression(
                                            SyntaxFactory.ParseTypeName(classDataTypeName))))))));

            var nullableParameters = parameters.Where(p => p.Type.IsReferenceType).ToArray();

            // Match the nullable-parameter interface while using valid values for other constructor parameters.
            var methodParams = new List<ParameterSyntax>();
            var nullableArgumentNames = nullableParameters.Length == 1
                ? new[] { "arg" }
                : nullableParameters.Select((_, index) => $"arg{index + 1}").ToArray();
            for (var index = 0; index < nullableParameters.Length; index++)
            {
                var fqType = nullableParameters[index].Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                var param = SyntaxFactory.Parameter(SyntaxFactory.Identifier(nullableArgumentNames[index]))
                    .WithType(SyntaxFactory.ParseTypeName(fqType));
                methodParams.Add(param);
            }

            // Add the expected parameter name for the thrown exception as the last argument
            var expectedParamNameParam = SyntaxFactory.Parameter(SyntaxFactory.Identifier("expectedParameterNameForException"))
                .WithType(SyntaxFactory.ParseTypeName("global::System.String"));
            methodParams.Add(expectedParamNameParam);

            var isDisposableType = namedTypeSymbol.AllInterfaces.Any(i => i.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) == "global::System.IDisposable");
            var validParameterDeclarations = new List<StatementSyntax>();
            var constructorArguments = new List<ArgumentSyntax>();
            var nullableArgumentIndex = 0;
            for (var index = 0; index < parameters.Length; index++)
            {
                if (parameters[index].Type.IsReferenceType)
                {
                    constructorArguments.Add(
                        SyntaxFactory.Argument(
                            SyntaxFactory.IdentifierName(nullableArgumentNames[nullableArgumentIndex])));
                    nullableArgumentIndex++;
                }
                else
                {
                    var parameterName = $"parameter{index + 1}";
                    var parameterValue = SyntaxFactory.InvocationExpression(
                        SyntaxFactory.MemberAccessExpression(
                            SyntaxKind.SimpleMemberAccessExpression,
                            SyntaxFactory.ThisExpression(),
                            SyntaxFactory.IdentifierName($"GetValidParameter{index + 1}")));
                    validParameterDeclarations.Add(
                        SyntaxFactory.LocalDeclarationStatement(
                            SyntaxFactory.VariableDeclaration(SyntaxFactory.IdentifierName("var"))
                                .WithVariables(
                                    SyntaxFactory.SingletonSeparatedList(
                                        SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier(parameterName))
                                            .WithInitializer(SyntaxFactory.EqualsValueClause(parameterValue))))));
                    constructorArguments.Add(
                        SyntaxFactory.Argument(SyntaxFactory.IdentifierName(parameterName)));
                }
            }

            var instanceCreation = SyntaxFactory.ObjectCreationExpression(
                    SyntaxFactory.ParseTypeName(namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)))
                .WithArgumentList(
                    SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(constructorArguments)));
            var instanceDeclaration = SyntaxFactory.VariableDeclaration(SyntaxFactory.IdentifierName("var"))
                .WithVariables(
                    SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier("instance"))
                            .WithInitializer(SyntaxFactory.EqualsValueClause(instanceCreation))));
            StatementSyntax instanceCreationStatement = isDisposableType
                ? SyntaxFactory.UsingStatement(
                    instanceDeclaration,
                    expression: null,
                    SyntaxFactory.Block())
                : SyntaxFactory.ExpressionStatement(
                    SyntaxFactory.AssignmentExpression(
                        SyntaxKind.SimpleAssignmentExpression,
                        SyntaxFactory.IdentifierName("_"),
                        instanceCreation));
            var constructionAction = SyntaxFactory.ParenthesizedLambdaExpression()
                .WithBlock(SyntaxFactory.Block(instanceCreationStatement));
            var exceptionAssertion = SyntaxFactory.InvocationExpression(
                SyntaxFactory.ParseExpression("global::Xunit.Assert.Throws<global::System.ArgumentNullException>"),
                SyntaxFactory.ArgumentList(
                    SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory.Argument(constructionAction))));
            var exceptionDeclaration = SyntaxFactory.LocalDeclarationStatement(
                SyntaxFactory.VariableDeclaration(SyntaxFactory.IdentifierName("var"))
                    .WithVariables(
                        SyntaxFactory.SingletonSeparatedList(
                            SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier("exception"))
                                .WithInitializer(SyntaxFactory.EqualsValueClause(exceptionAssertion)))));

            var parameterList = SyntaxFactory.ParameterList(SyntaxFactory.SeparatedList(methodParams));

            var parameterNameAssertion = SyntaxFactory.ExpressionStatement(
                SyntaxFactory.InvocationExpression(
                    SyntaxFactory.ParseExpression("global::Xunit.Assert.Equal"),
                    SyntaxFactory.ArgumentList(
                        SyntaxFactory.SeparatedList(new[]
                        {
                            SyntaxFactory.Argument(SyntaxFactory.IdentifierName("expectedParameterNameForException")),
                            SyntaxFactory.Argument(
                                SyntaxFactory.MemberAccessExpression(
                                    SyntaxKind.SimpleMemberAccessExpression,
                                    SyntaxFactory.IdentifierName("exception"),
                                    SyntaxFactory.IdentifierName("ParamName")))
                        }))));
            var methodStatements = new List<StatementSyntax>(validParameterDeclarations)
            {
                exceptionDeclaration,
                parameterNameAssertion
            };
            var methodBody = SyntaxFactory.Block(methodStatements);

            var methodDecl = SyntaxFactory.MethodDeclaration(
                    SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.VoidKeyword)),
                    SyntaxFactory.Identifier("ThrowsArgumentNullException"))
                .WithAttributeLists(SyntaxFactory.List(new[] { theoryAttr, classDataAttr }))
                .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword)))
                .WithParameterList(parameterList)
                .WithBody(methodBody);

            ctorDeclaration = ctorDeclaration.AddMembers(methodDecl);
            return ctorDeclaration;
        }

        private static AttributeListSyntax GetTheoryAttribute(INamedTypeSymbol namedTypeSymbol)
        {
            var theoryAttributeName = IsWpfUiElement(namedTypeSymbol)
                ? "global::Xunit.WpfTheory"
                : "global::Xunit.Theory";
            var theoryAttr = SyntaxFactory.AttributeList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Attribute(SyntaxFactory.ParseName(theoryAttributeName))));
            return theoryAttr;
        }

        private static ClassDeclarationSyntax GenerateGetClassInstanceMethod(
            ClassDeclarationSyntax ctorDeclaration,
            INamedTypeSymbol namedTypeSymbol,
            ImmutableArray<IParameterSymbol> parameters)
        {
            var parameterDeclarations = parameters
                .Select((_, index) => SyntaxFactory.LocalDeclarationStatement(
                    SyntaxFactory.VariableDeclaration(SyntaxFactory.IdentifierName("var"))
                        .WithVariables(
                            SyntaxFactory.SingletonSeparatedList(
                                SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier($"parameter{index + 1}"))
                                    .WithInitializer(
                                        SyntaxFactory.EqualsValueClause(
                                            SyntaxFactory.InvocationExpression(
                                                SyntaxFactory.MemberAccessExpression(
                                                    SyntaxKind.SimpleMemberAccessExpression,
                                                    SyntaxFactory.ThisExpression(),
                                                    SyntaxFactory.IdentifierName($"GetValidParameter{index + 1}")))))))))
                .ToArray();
            var constructorArguments = parameters
                .Select((_, index) => SyntaxFactory.Argument(
                    SyntaxFactory.IdentifierName($"parameter{index + 1}")))
                .ToArray();
            var instanceCreation = SyntaxFactory.ObjectCreationExpression(
                    SyntaxFactory.ParseTypeName(namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)))
                .WithArgumentList(
                    SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(constructorArguments)));
            var returnStatement = SyntaxFactory.ReturnStatement(instanceCreation);
            var methodStatements = new List<StatementSyntax>(parameterDeclarations)
            {
                returnStatement
            };
            var method = SyntaxFactory.MethodDeclaration(
                    SyntaxFactory.ParseTypeName(namedTypeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)),
                    SyntaxFactory.Identifier("GetClassInstance"))
                .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword)))
                .WithParameterList(SyntaxFactory.ParameterList())
                .WithBody(SyntaxFactory.Block(methodStatements));

            return ctorDeclaration.AddMembers(method);
        }

        private static ClassDeclarationSyntax GenerateGetValidParameterMethods(
            ClassDeclarationSyntax ctorDeclaration,
            INamedTypeSymbol namedTypeSymbol,
            IMethodSymbol constructor,
            ImmutableArray<IParameterSymbol> parameters,
            string testSourcesNamespace)
        {
            var constructorParameters = constructor.Parameters;
            var methodName = constructorParameters.Length > 0
                ? "ConstructorWith" + string.Join("_", constructorParameters.Select(p => GetTypeIdentifierName(p.Type)))
                : "Constructor";
            var className = $"{namedTypeSymbol.Name}Class";
            for (var index = 0; index < parameters.Length; index++)
            {
                var parameterType = SyntaxFactory.ParseTypeName(
                    parameters[index].Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
                var dataMethod = SyntaxFactory.InvocationExpression(
                    SyntaxFactory.ParseExpression(
                        $"global::{testSourcesNamespace}.{className}.{methodName}Method.GetValidParameter{index + 1}"),
                    SyntaxFactory.ArgumentList());
                var method = SyntaxFactory.MethodDeclaration(
                        parameterType,
                        SyntaxFactory.Identifier($"GetValidParameter{index + 1}"))
                    .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.ProtectedKeyword)))
                    .WithParameterList(SyntaxFactory.ParameterList())
                    .WithBody(SyntaxFactory.Block(SyntaxFactory.ReturnStatement(dataMethod)));

                ctorDeclaration = ctorDeclaration.AddMembers(method);
            }

            return ctorDeclaration;
        }

        private static ClassDeclarationSyntax GenerateGetInstanceMethod(
            ClassDeclarationSyntax ctorDeclaration,
            INamedTypeSymbol namedTypeSymbol)
        {
            AttributeListSyntax factAttribute = GetFactAttribute(namedTypeSymbol);
            var instanceDeclaration = SyntaxFactory.VariableDeclaration(SyntaxFactory.IdentifierName("var"))
                .WithVariables(
                    SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier("instance"))
                            .WithInitializer(
                                SyntaxFactory.EqualsValueClause(
                                    SyntaxFactory.InvocationExpression(
                                        SyntaxFactory.IdentifierName("GetClassInstance"),
                                        SyntaxFactory.ArgumentList())))));
            var notNullAssertion = SyntaxFactory.ExpressionStatement(
                SyntaxFactory.InvocationExpression(
                    SyntaxFactory.ParseExpression("global::Xunit.Assert.NotNull"),
                    SyntaxFactory.ArgumentList(
                        SyntaxFactory.SingletonSeparatedList(
                            SyntaxFactory.Argument(SyntaxFactory.IdentifierName("instance"))))));
            var isDisposableType = namedTypeSymbol.AllInterfaces.Any(i =>
                i.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) == "global::System.IDisposable");
            var methodBody = isDisposableType
                ? SyntaxFactory.Block(
                    SyntaxFactory.UsingStatement(
                        instanceDeclaration,
                        expression: null,
                        SyntaxFactory.Block(notNullAssertion)))
                : SyntaxFactory.Block(
                    SyntaxFactory.LocalDeclarationStatement(instanceDeclaration),
                    notNullAssertion);
            var method = SyntaxFactory.MethodDeclaration(
                    SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.VoidKeyword)),
                    SyntaxFactory.Identifier("CreatesInstance"))
                .WithAttributeLists(SyntaxFactory.SingletonList(factAttribute))
                .WithModifiers(SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword)))
                .WithParameterList(SyntaxFactory.ParameterList())
                .WithBody(methodBody);

            return ctorDeclaration.AddMembers(method);
        }

        private static AttributeListSyntax GetFactAttribute(INamedTypeSymbol namedTypeSymbol)
        {
            var factAttributeName = IsWpfUiElement(namedTypeSymbol)
                ? "global::Xunit.WpfFact"
                : "global::Xunit.Fact";
            var factAttribute = SyntaxFactory.AttributeList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Attribute(SyntaxFactory.ParseName(factAttributeName))));
            return factAttribute;
        }

        private static ClassDeclarationSyntax AddThrowsNullReferenceExceptionTheoryDataClass(
            ClassDeclarationSyntax classDeclaration,
            INamedTypeSymbol namedTypeSymbol,
            IMethodSymbol methodSymbol,
            string methodSignature,
            IParameterSymbol[] parameters)
        {
            var constructorIdentifier = $"ThrowsArgumentNullExceptionTheoryData";

            var modifiers = SyntaxFactory.TokenList(
                SyntaxFactory.Token(SyntaxKind.PublicKeyword),
                SyntaxFactory.Token(SyntaxKind.SealedKeyword));

            var comments = new[]
            {
                SyntaxFactory.Comment("///<summary>"),
                SyntaxFactory.Comment("/// TheoryData class for <see cref=\"ThrowsArgumentNullException\" />."),
                SyntaxFactory.Comment("///<summary>")
            };

            var paramList = new List<string>();
            foreach (var parameterSymbol in parameters)
            {
                var name = parameterSymbol.Type.IsReferenceType || parameterSymbol.NullableAnnotation == NullableAnnotation.NotAnnotated
                    ? $"global::NetTestRegimentation.Scenarios.ArgumentNullExceptionParameter.NullableParameter"
                    : "global::NetTestRegimentation.Scenarios.ArgumentNullExceptionParameter.FixedParameter";
                paramList.Add(name);
            }

            var paramsString = string.Join(", ", paramList);

            var nodes = new List<BaseTypeSyntax>
            {
                SyntaxFactory.SimpleBaseType(SyntaxFactory.IdentifierName($"global::NetTestRegimentation.AbstractTheoryWithNullablePermutations<{paramsString}>"))
            };

            var baseItems = SyntaxFactory.SeparatedList(nodes);
            var baseList = SyntaxFactory.BaseList(baseItems);

            var ctorDeclaration = SyntaxFactory.ClassDeclaration(constructorIdentifier)
                .WithModifiers(modifiers)
                .WithLeadingTrivia(comments)
                .WithBaseList(baseList);

            return classDeclaration.AddMembers(ctorDeclaration);
        }
    }
}
