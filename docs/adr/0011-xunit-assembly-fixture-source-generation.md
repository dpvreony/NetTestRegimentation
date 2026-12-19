# ADR 0011: xUnit assembly fixture source generation

## Status

Accepted

## Context

Test assemblies should register `TestLifecycleFixture` only when they contain tests that implement lifecycle tracking.

## Decision

Provide `NetTestRegimentation.XUnit.SourceGenerator`, an incremental C# source generator that scans compilation types for `ITrackTestExecution`. It emits `[assembly: Xunit.AssemblyFixture(typeof(TestLifecycleFixture))]` only when usage exists.

## Consequences

- Existing test classes do not need manual assembly attributes.
- Assemblies without tracked test execution do not register the fixture.
- The generator is an analyzer-only project reference and does not become a runtime dependency.
