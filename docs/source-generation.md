# Source generation

## .NET tool generator

`nettestregimentation-sourcegen --project-path <test-project.csproj>` generates test classes for public, non-abstract classes found in direct and transitive project references. Package references are not included.

Add `--whatif` to preview generated files without writing them.

Generated tests cover constructor tests, method parameter null checks, parameter validation, range validation, properties, and related interface contracts supported by the existing generator.

## XUnit assembly fixture generator

The `NetTestRegimentation.XUnit.SourceGenerator` Roslyn analyzer detects types implementing `ITrackTestExecution` in a compilation. When usage is found, it generates an assembly fixture attribute for `TestLifecycleFixture`.

Wire the project as an analyzer-only project reference:

```xml
<ProjectReference Include="..\NetTestRegimentation.XUnit.SourceGenerator\NetTestRegimentation.XUnit.SourceGenerator.csproj"
                  OutputItemType="Analyzer"
                  ReferenceOutputAssembly="false" />
```

Assemblies that do not use `ITrackTestExecution` do not receive the fixture attribute.
