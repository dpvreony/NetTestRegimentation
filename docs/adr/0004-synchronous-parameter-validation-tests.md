# ADR 0004: Synchronous parameter validation tests

## Status

Accepted

## Context

Methods may reject invalid parameter values with `ArgumentException` or one of its specialized exceptions.

## Decision

Provide `ITestMethodWithParameterValidation<TArg...>` contracts for invalid parameter values that require `ArgumentException`. Each contract supplies the invalid value and expected parameter name.

## Consequences

- Validation behavior is represented independently from null and range behavior.
- Consumers can implement one contract per parameter-count shape.
