# 0007 — Coordinate module writes with an explicit PostgreSQL transaction

- Status: Accepted and extended in Lab 04
- Date: 2026-08-04

## Context

`EnrollLearner` must verify a learner, reserve a course seat, and insert an enrollment atomically. The three operations belong to different modules and use three independent EF Core `DbContext` types. A successful HTTP response must mean that every write committed, while any expected or unexpected exception must roll back the complete operation.

EF Core contexts cannot share a transaction unless they use the same underlying relational connection. At the same time, the modules must retain separate contexts, schemas, migration histories, and persistence adapters.

## Decision

The API registers one scoped `NpgsqlConnection` and a scoped `DatabaseSession` in `Academy.Database`. `EnrollLearner` starts one explicit `ReadCommitted` transaction. Every participating persistence adapter enlists its own context with `UseTransactionAsync` before accessing the database.

The transaction commits only after the learner check, atomic seat reservation, Enrollment insert, and typed notification outbox insert have all succeeded. The outbox message belongs to the business transaction because it is the durable promise to perform the later effect. The final Notification does not: it is created eventually after commit. An exception inside the boundary causes an explicit rollback. If rollback itself fails, that failure is treated as unexpected because the transaction outcome is uncertain; it reaches the global exception handler as a `500` response.

Each manually registered context is enriched through Aspire's `EnrichNpgsqlDbContext`. Health checks, Npgsql tracing, metrics, and logging remain enabled. Implicit EF retries are deliberately disabled because the multi-context transaction has an explicit boundary. If retries are required, they must wrap the complete transaction, not an individual context operation inside it.

## Consequences

- The atomic boundary is visible in application execution and integration tests: seat, Enrollment, and outbox commit or roll back together.
- Notification availability and delivery are outside that boundary and cannot roll back a confirmed Enrollment.
- Each module keeps its own context and writes only its own schema.
- Infrastructure projects depend technically on `Academy.Database`; Domain, Application, Contracts, and Presentation do not.
- A normal return means commit, while any exception means rollback or an unexpected failure if rollback cannot be confirmed.
- All contexts in one scope share the same `NpgsqlConnection`, so their database operations must be awaited sequentially. Running them concurrently with `Task.WhenAll` is not supported.
- Retrying the complete operation remains an explicit future design choice.
