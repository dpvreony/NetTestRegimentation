# ADR 0002: Constructor test contracts

## Status

Accepted

## Context

Constructors need checks for successful instance creation and for null arguments.

## Decision

Use `ITestConstructorMethod` for instance creation and `ITestConstructorMethodWithNullableParameters<TArg...>` for constructor null validation. Constructor interfaces combine instance verification with method parameter validation where appropriate.

## Consequences

- Constructor success and failure are explicit test categories.
- The existing generated test class can cover constructors separately from ordinary methods.
