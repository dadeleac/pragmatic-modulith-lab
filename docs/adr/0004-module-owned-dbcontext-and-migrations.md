# 0004 — Let the first module own its DbContext and migrations

- Status: Accepted for Lab 01
- Date: 2026-08-03

## Context

EF Core `DbContext` already provides change tracking and a transactional `SaveChanges` for one context. Coordination becomes a separate problem only when one use case writes through multiple contexts.

Lab 01 has one module and one context. Implementing a central migration model or a cross-context transaction coordinator now would create machinery with nothing meaningful to coordinate.

## Decision

Courses owns:

- `CoursesDbContext`;
- the `courses` PostgreSQL schema;
- the initial EF migration and snapshot;
- `courses.__ef_migrations_history`.

Aspire models migration execution as a resource. That resource waits for the `academy` database, receives its connection string, runs `dotnet ef database update`, and must finish before the API starts. The API never applies migrations itself.

The first-class Aspire EF migration integration is currently a preview package. Stable Aspire 13.4.6 remains in use elsewhere, and the preview dependency is accepted locally because making migration ordering observable is part of this lab. It must be reassessed before treating the mechanism as a deployment strategy.

## Deferred alternatives

When a second runtime context participates, implement and compare:

- **A:** one runtime and migration DbContext;
- **B:** one runtime context and migration history per module;
- **C:** runtime context per module plus one centralized migration context.

The alternatives should live in frozen experiment branches. Tests must cover boundary enforcement, model drift, transaction behavior, and operational migration steps before selecting a new baseline.

## Consequences

- Lab 01 uses EF's native single-context transaction and no custom Unit of Work.
- Runtime model and migration snapshot cannot drift between different context types yet.
- The schema can be created before the API begins accepting traffic.
- This decision provides no evidence about multi-context atomicity or centralized migration ownership; claiming otherwise would be premature.
