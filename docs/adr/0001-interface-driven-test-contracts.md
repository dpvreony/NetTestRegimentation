# ADR 0001: Interface-driven test contracts

## Status

Accepted

## Context

Unit tests in the same project often repeat the same Arrange-Act-Assert structure and can omit important failure categories.

## Decision

Expose test patterns as public interfaces. Test classes implement the contracts for constructor, synchronous method, asynchronous method, range, parameter validation, and EF behaviors.

## Consequences

- Consumers can discover and adopt test patterns through types.
- The interfaces document required test methods and parameter shapes.
- Generic overloads support up to sixteen parameters without changing the core pattern.
