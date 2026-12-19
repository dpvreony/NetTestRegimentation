# ADR 0009: xUnit test lifecycle tracking

## Status

Accepted

## Context

Logging behavior needs the actual final test result without relying on disposal or `IAsyncLifetime` cleanup.

## Decision

Introduce `ITrackTestExecution` and implement it in `TestWithLoggingBase`. Use xUnit 4 `INotifyTestLifecycleAsync` and `TestContext.Current.TestState.Result` to start and finish lifecycle tracking.

## Consequences

- Lifecycle state is per test instance.
- Disposal is not used as a success or failure signal.
- Test classes outside `TestWithLoggingBase` execute normally.
