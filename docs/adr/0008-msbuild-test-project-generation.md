# ADR 0008: MSBuild test-project generation

## Status

Accepted

## Context

A large set of public classes and methods causes repetitive test scaffolding and generated test drift.

## Decision

Use an incremental Roslyn-based .NET tool generator for test project code. Generate only for public, non-abstract classes found in direct and transitive project references, and exclude package references.

## Consequences

- Test code is regenerated consistently from production type metadata.
- Unsupported or unresolved MSBuild workspaces remain visible in workspace diagnostics.
- `--whatif` supports preview-only generation.
