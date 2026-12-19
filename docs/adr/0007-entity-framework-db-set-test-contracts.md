# ADR 0007: Entity Framework DB set test contracts

## Status

Accepted

## Context

EF-backed test cases repeatedly need insert and duplicate-key behavior coverage.

## Decision

Define `ITestEntityFrameworkDbSetProperty` with `AllowsInsert` and `PreventsDuplicateInsert` test methods.

## Consequences

- EF behavior is discoverable as a dedicated test category.
- Database setup remains owned by the implementing test class.
