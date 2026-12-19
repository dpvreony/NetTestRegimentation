# .NET Test Regimentation

.NET Test Regimentation provides interface-driven unit-test contracts and source generators that enforce repetitive testing patterns.

The structuring model follows [Structuring Unit Tests](https://haacked.com/archive/2012/01/02/structuring-unit-tests.aspx/), with additional contracts for constructor, method, parameter, range, async, and xUnit lifecycle behavior.

## Test type groups

- **Constructor tests:** Verify instance creation and null constructor parameters.
- **Synchronous method tests:** Verify null arguments, parameter validation, and range validation.
- **Asynchronous method tests:** Verify null, parameter-validation, and range-validation failures through tasks.
- **Entity Framework tests:** Verify DB set insert and duplicate-key behavior.
- **xUnit lifecycle tests:** Track test state and conditionally buffer logs in continuous integration runs.

See [Test type groups](docs/test-types.md) for the complete interface list.

## Source generator tool

Run `nettestregimentation-sourcegen --project-path <test-project.csproj>` to generate test code for public, non-abstract classes in the test project's direct and transitive project references. Package references are not selected. The projects and their references must be loadable by MSBuild; check workspace warnings and errors if expected code is missing.

Add `--whatif` to report what would be generated without writing files.

## XUnit source generator

Add `NetTestRegimentation.XUnit.SourceGenerator` as an analyzer-only project reference to test projects using `ITrackTestExecution`. The generator automatically registers `TestLifecycleFixture` when it detects tracked test classes.

See [Source generation](docs/source-generation.md) and [xUnit logging and lifecycle](docs/xunit.md).

## Continuous integration logging

Pass `ContinuousIntegration` to the MTP v2 runner:

```shell
dotnet test -- ContinuousIntegration
```

Passing and skipped tests discard buffered logs. Failed tests flush their buffered entries once.

## Documentation

- [Documentation index](docs/README.md)
- [Test type groups](docs/test-types.md)
- [Architecture decision records](docs/adr/README.md)
