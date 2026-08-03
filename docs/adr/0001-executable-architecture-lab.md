# 0001 — Use an executable architecture lab

- Status: Accepted
- Date: 2026-08-03

## Context

Architectural labels hide implementation and operational costs. A diagram cannot show how a migration fails, how a cross-cutting concern reaches a use case, or whether a boundary is enforced by convention or compilation.

This repository must also remain distinct from any future migration of a real system.

## Decision

Build the repository as a sequence of small, releasable labs. Each stable release contains an executable baseline, automated checks, a guided tour, and explicit unresolved questions.

Competing implementations are created only when the relevant problem exists. Alternatives that cannot coexist clearly on `main` are preserved in tagged `experiment/*` branches.

## Consequences

- Readers can run and modify the architecture instead of accepting prose claims.
- A lab optimizes for explanation and comparison rather than maximum feature coverage.
- Decisions may be replaced by later evidence.
- The repository must not be presented as a drop-in production template or a migration plan.
