# ADR 0006: Asynchronous method test contracts

## Status

Accepted

## Context

Asynchronous methods need exception assertions that await the returned task rather than invoke synchronous exception helpers.

## Decision

Provide async counterparts for null, general parameter validation, and range validation. Non-generic catch-all contracts expose `ThrowsArgumentNullExceptionAsync`, `ThrowsArgumentExceptionAsync`, and `ThrowsArgumentOutOfRangeExceptionAsync`; generic overloads cover parameter counts.

## Consequences

- Async test implementations use task-aware assertions.
- Async exception categories remain grouped consistently with synchronous categories.
