# Lab 05 guided tour — EF Core versus Dapper cross-schema reads

Lab 05 adds `GET /api/enrollments?page=1&pageSize=20`, an Enrollments-owned informational projection across `enrollments`, `learners`, and `courses`. The release baseline is the EF implementation on `lab/05-cross-schema-reads`; the same contract and behavioral integration tests use Dapper on `experiment/05-dapper-cross-schema-reads`. Lab 04 remains available at tag `v0.4.0`.

## The boundary being tested

Purely informational reads may consult multiple schemas in the owning use case's Infrastructure adapter. Reads that condition a write or protect an invariant still use the owning module's public contract and, where possible, one atomic capability. `ILearnerDirectory` and `ICourseSeatReservations` therefore remain unchanged.

The returned `EnrollmentDetailsDto` is a flat query model, not a composition of module DTOs. Notifications is absent because its state is eventual rather than canonical Enrollment information.

## Run the EF baseline

Start Aspire, open Scalar, create a Course, Learner, and Enrollment, then call:

```http
GET /api/enrollments?page=1&pageSize=20
```

Open the API trace in the Aspire dashboard. EF naturally emits two commands: `LongCountAsync`, then an ordered and paged projection. The internal no-tracking context duplicates only the required columns, maps every table with `ExcludeFromMigrations`, and rejects `SaveChanges`. It owns no migrations. Under Read Committed the total and items may observe different moments.

The owner context adds `ix_enrollments_enrolled_at_utc_id` for deterministic `EnrolledAtUtc DESC, Id DESC` pagination. Always pass `--context Academy.Enrollments.Infrastructure.Persistence.EnrollmentsDbContext` to Enrollments migration tooling; the read context must never be used for drift or migrations.

## Compare Dapper

Switch to `experiment/05-dapper-cross-schema-reads`, repeat the same requests, and inspect the trace again. Only this informational reader changes. EF still owns every write path; Dapper opens a connection from the existing `NpgsqlDataSource` and executes one parameterized statement whose derived totals table and lateral join preserve `TotalCount` even for an empty page.

| Aspect | EF read DbContext | Dapper |
|---|---|---|
| Expression | LINQ | SQL |
| Duplicated physical mapping | Yes | No |
| Manual SQL | No | Yes |
| Row mapping | EF | Dapper |
| Natural commands | 2 | 1 statement |
| Total/items consistency | Two possible snapshots | One snapshot |
| Additional dependency | No | Dapper |
| Main risk | Global context / mapping drift | Physical SQL drift |

Do not infer an absolute performance winner from this small dataset. Compare the generated SQL, trace duration, mapping code, and maintenance fit. PostgreSQL views remain deferred until repeated SQL, a database contract, or deployment requirements provide concrete pressure.
