# Test type groups

Test contracts are grouped by the kind of API under test. Implement the interface on the test class or generated test class and implement the named test method.

## Constructor tests

- `ITestConstructorMethod` verifies that a constructor returns an instance.
- `ITestConstructorMethodWithNullableParameters<TArg...>` combines constructor instance verification with null argument checks for constructors that accept between one and sixteen nullable parameters.

Implementations should verify the instance and parameter names of `ArgumentNullException` failures.

## Synchronous method tests

- `ITestMethodWithNullableParameters<TArg...>` verifies `ArgumentNullException` for null arguments.
- `ITestMethodWithParameterValidation<TArg...>` verifies `ArgumentException` for invalid parameter values.
- `ITestMethodWithRangeParameters<TArg...>` verifies `ArgumentOutOfRangeException` for out-of-range values.

Generic overloads are available for one to sixteen parameters. The non-generic catch-all interfaces are available for custom test implementations.

## Asynchronous method tests

- `ITestAsyncMethodWithNullableParameters` and its generic overloads verify null arguments for asynchronous methods.
- `ITestAsyncMethodWithParameterValidation` and its generic overloads verify invalid arguments for asynchronous methods.
- `ITestAsyncMethodWithRangeParameters` and its generic overloads verify range errors for asynchronous methods.

The generic overloads accept one to sixteen parameters and expose `ThrowsArgumentNullExceptionAsync`, `ThrowsArgumentExceptionAsync`, or `ThrowsArgumentOutOfRangeExceptionAsync` as appropriate.

## Entity Framework tests

`ITestEntityFrameworkDbSetProperty` groups database-set behavior tests:

- `AllowsInsert` verifies that a valid entity can be inserted.
- `PreventsDuplicateInsert` verifies that a duplicate key is rejected.

## xUnit lifecycle tests

`ITrackTestExecution` is implemented by `TestWithLoggingBase`. It reports `Running`, `Passed`, `Failed`, `Skipped`, or `NotRun` through the xUnit lifecycle observer.

The source generator automatically registers `TestLifecycleFixture` when a tracked test implementation is present in the assembly.
