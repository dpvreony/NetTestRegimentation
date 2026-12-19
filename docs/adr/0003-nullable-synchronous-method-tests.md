# ADR 0003: Nullable synchronous method tests

## Status

Accepted

## Context

Synchronous methods commonly guard reference parameters against null values.

## Decision

Provide `ITestMethodWithNullableParameters<TArg...>` contracts that require `ThrowsArgumentNullException` and expose parameter names as test data. Support one through sixteen generic parameters.

## Consequences

- Null guard coverage is discoverable and structurally consistent.
- A catch-all non-generic interface remains available for custom implementations.
