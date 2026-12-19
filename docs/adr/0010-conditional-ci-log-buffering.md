# ADR 0010: Conditional CI log buffering

## Status

Accepted

## Context

CI output is noisy when every passing test emits logs. A test also needs final result information before deciding whether to publish its logs.

## Decision

Detect the exact, case-insensitive `ContinuousIntegration` runner argument. In CI mode, buffer per-test log entries under a lock and discard them for passed, skipped, and not-run tests. Flush failed tests exactly once in original order.

## Consequences

- Normal execution remains direct to `ITestOutputHelper`.
- Parallel tests have isolated buffers.
- Concurrent writes cannot publish duplicates or writes after finalization.
