# 0008 — Reuse structural rules only in architecture tests

- Status: Accepted for Lab 02
- Date: 2026-08-03

## Context

Learners is the second module using the Contracts plus single implementation-project shape introduced by Courses. The same dependency rules now need to protect two sets of Domain, Application, Infrastructure, Presentation, and Contracts namespaces.

Copying every ArchUnitNET rule would make the policy easy to read locally but easy to change inconsistently. Generalizing runtime composition, persistence, exception handling, or application interfaces would instead introduce production abstractions merely because two modules look similar.

## Decision

Reuse the mechanics for constructing and checking the common layer rules only inside `Academy.ArchitectureTests`. Keep module-specific test classes so failures and exceptional rules remain visible for Courses and Learners.

Keep all runtime code explicit within its owning module. Do not create a production `Common`, `BuildingBlocks`, generic module registrar, shared persistence adapter, generic repository, or shared exception pipeline in Lab 02.

Add explicit rules preventing either module implementation or Contracts assembly from depending on the other module in the current baseline.

## Consequences

- Structural policy changes remain consistent across peer modules.
- Each module still has readable, independently named architecture tests.
- Runtime duplication remains visible evidence rather than being hidden behind an early framework.
- A future abstraction must be justified by concrete maintenance or behavior pressure, not by visual similarity alone.
- When a legitimate inter-module consumer appears, the isolation rule must evolve to allow only the consumed Contracts assembly while continuing to reject implementation references.
