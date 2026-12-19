# xUnit logging and lifecycle

`TestWithLoggingBase` preserves the existing protected `Logger` and `LoggerFactory` members.

## Normal execution

Each Microsoft.Extensions.Logging entry is written directly to `ITestOutputHelper`.

## Continuous integration execution

Pass the exact runner argument `ContinuousIntegration`, with or without `--` or `-`, using:

```shell
dotnet test -- ContinuousIntegration
```

Argument matching is case-insensitive and exact. Unrelated arguments do not activate buffering.

In CI mode:

- entries are stored in the individual test logger instance;
- concurrent writes are synchronized;
- passed tests discard buffered entries;
- failed tests flush entries once, in original order;
- skipped and not-run tests are discarded and marked appropriately.

## Lifecycle

The xUnit lifecycle fixture maps `TestContext.Current.TestState.Result` into `TestExecutionStatus` and calls `ITrackTestExecution` when the current test class instance implements it.

Static test methods and test classes that do not implement `ITrackTestExecution` continue normally.
