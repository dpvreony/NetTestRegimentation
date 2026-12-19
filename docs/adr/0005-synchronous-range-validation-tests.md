# ADR 0005: Synchronous range validation tests

## Status

Accepted

## Context

Numeric and similar range constraints need separate `ArgumentOutOfRangeException` coverage.

## Decision

Provide `ITestMethodWithRangeParameters` and generic overloads named `ITestMethodWithRangeParameters<TArg...>` for methods requiring range validation.

## Consequences

- Range failures are grouped as a distinct test type.
- Generic overloads preserve parameter-count-specific test data shapes.
