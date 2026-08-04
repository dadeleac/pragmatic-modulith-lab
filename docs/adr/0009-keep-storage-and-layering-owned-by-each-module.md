# 0009 — Keep storage and layering owned by each module

- Status: Accepted for Lab 03; clarified for Lab 05
- Date: 2026-08-04

## Context

Lab 03 adds a third module and a use case that coordinates existing module capabilities. Sharing a database can easily blur ownership through cross-schema tables, shared contexts, centralized migrations, or a growing shared project. The lab also needs one concrete example of project-per-layer packaging to compare with the pragmatic two-project structure used by Courses and Learners.

## Decision

Every module owns its EF Core context, PostgreSQL schema, migration files, migration history table, and independent Aspire migration resource. The API waits for `courses-migrations`, `learners-migrations`, and `enrollments-migrations` before it starts.

Enrollments uses one project for each layer plus Contracts and a bootstrap project:

- `Academy.Enrollments.Domain`;
- `Academy.Enrollments.Application`;
- `Academy.Enrollments.Infrastructure`;
- `Academy.Enrollments.Presentation`;
- `Academy.Enrollments.Contracts`;
- `Academy.Enrollments` for composition.

Cross-module behavior uses Contracts. No foreign keys cross the `courses`, `learners`, and `enrollments` schemas. Existence is checked through the owning module inside the explicit transaction. `Academy.Database` contains only shared PostgreSQL connection and transaction mechanics and may be referenced only by Infrastructure or application composition.

Write ownership remains strict. Lab 05 adds one explicit exception for purely informational read models: an Infrastructure adapter owned by the querying use case may project across physical schemas. That adapter alone knows the external schema names; it does not share entities, expose an owning DbContext, or acquire migration ownership. A read that conditions a write or protects an invariant must still call the owning module's public Contract, ideally through one atomic capability that combines the read and modification.

## Consequences

- Modules can evolve and apply migrations independently.
- Enrollments makes physical layer boundaries directly inspectable and testable.
- The database does not enforce cross-module referential integrity; application coordination and transaction tests carry that responsibility.
- A small amount of technical infrastructure is shared to make one PostgreSQL transaction possible.
- Architecture tests protect the shared project from acquiring domain abstractions, generic repositories, or a generic unit of work.
