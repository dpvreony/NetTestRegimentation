# NetTestRegimentation Source Generator .NET Tool

This command-line tool inspects a C# test project and generates unit-test source code for eligible public classes in referenced `NetTestRegimentation` assemblies. It emits test classes for public constructors, instance and static methods, and properties. Constructor test classes include a `GetClassInstance()` factory and a basic instance-creation test.

The project aims to reduce the maintenance cost of straightforward tests, such as instance creation and parameter-injection validation, so developers can spend more time on tests that verify meaningful behavior.

## Run

Run the tool with the path to the test project's `.csproj` file:

```powershell
dotnet run --project src\NetTestRegimentation.SourceGenerator.DotNetTool\NetTestRegimentation.SourceGenerator.DotNetTool.csproj -- --project-path path\to\MyProject.UnitTests.csproj
```

The `--project-path` option is required and must identify an existing `.csproj` file. The tool can also be installed as a .NET tool under the command name `nettestregimentation-sourcegen`.

## Test source data is user-provided

The tool generates calls to valid-parameter methods, but it does **not** generate the corresponding test data. Create the required static methods in the test project's `TestSources` namespace before compiling the generated tests. Each method must return a value compatible with its corresponding constructor parameter.

For example, for a test project whose assembly name is `NetTestRegimentation.UnitTests`, a target class in `SourceGenerator.DotNetTool.CommandLine` named `SourceGeneratorCommandLineArgModel`, and a constructor taking `FileInfo` and `bool`, the generated calls follow this pattern:

```csharp
global::NetTestRegimentation.UnitTests.TestSources.SourceGenerator.DotNetTool.CommandLine.SourceGeneratorCommandLineArgModelClass.ConstructorWithFileInfo_BooleanMethod.Parameter1()
global::NetTestRegimentation.UnitTests.TestSources.SourceGenerator.DotNetTool.CommandLine.SourceGeneratorCommandLineArgModelClass.ConstructorWithFileInfo_BooleanMethod.Parameter2()
```

Provide a `SourceGeneratorCommandLineArgModelClass` type under that namespace, a nested `ConstructorWithFileInfo_BooleanMethod` type, and public static parameter methods with matching return types, for example:

```csharp
namespace NetTestRegimentation.UnitTests.TestSources.SourceGenerator.DotNetTool.CommandLine
{
    public static class SourceGeneratorCommandLineArgModelClass
    {
        public static class ConstructorWithFileInfo_BooleanMethod
        {
            public static global::System.IO.FileInfo Parameter1() => new("test.txt");

            public static bool Parameter2() => false;
        }
    }
}
```

The constructor-specific method name uses the constructor parameter type identifiers, in declaration order, joined with underscores after `ConstructorWith`. Parameter methods are numbered by constructor parameter position, starting at `Parameter1`.
