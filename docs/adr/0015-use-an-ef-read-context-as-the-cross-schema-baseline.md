# 0015 — Use an EF read context as the cross-schema baseline

- Status: Accepted for Lab 05
- Date: 2026-08-04

## Context

The team wants to compare a small EF Core read model with a purpose-built Dapper query while keeping the HTTP contract, use case, index, and tests identical.

## Decision

The Lab 05 baseline uses an internal, no-tracking `EnrollmentReadDbContext` in Enrollments.Infrastructure. Its minimal technological models map three schemas with `ExcludeFromMigrations`; saving is blocked. Explicit LINQ joins execute a count and a paged projection. The alternative is preserved on `experiment/05-dapper-cross-schema-reads` and uses one parameterized PostgreSQL statement.

PostgreSQL views are deferred until repeated SQL, a database contract, or deployment pressure makes them useful.

## Consequences

- EF offers LINQ and familiar mapping without a new package, but duplicates physical mapping and can drift.
- `ExcludeFromMigrations` prevents migration ownership; it does not detect external schema drift.
- Count and items are two Read Committed statements and can observe different moments.
- The context must remain use-case-owned rather than grow into a global read context.
- Dapper removes the duplicated EF model but owns SQL and its physical drift risk; neither option is universally faster.
