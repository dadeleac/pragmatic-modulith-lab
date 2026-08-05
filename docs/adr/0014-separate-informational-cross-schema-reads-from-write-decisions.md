# 0014 — Separate informational cross-schema reads from write decisions

- Status: Accepted for Lab 05
- Date: 2026-08-04

## Context

An enrollment list needs learner and course display data. Calling three public module APIs would add orchestration and round trips to a projection that makes no business decision. The same shortcut would be unsafe when a read protects a write invariant.

## Decision

Purely informational reads may query multiple schemas inside the Infrastructure adapter owned by the use case. `GET /api/enrollments` is owned by Enrollments and returns a flat query-specific contract. Infrastructure is the only layer that knows the external tables.

If a read conditions a write or protects an invariant, it must use the owning module's public contract. When possible, that contract combines the read and modification atomically. Enrollment therefore continues to use `ILearnerDirectory` and `ICourseSeatReservations`; it never reads `available_seats` to decide outside Courses.

## Consequences

- Informational projections avoid artificial cross-module API composition.
- Write ownership, invariants, and the Lab 03 transaction remain unchanged.
- Physical schema coupling is explicit and isolated in one adapter.
- No entities or owning DbContexts are shared.
