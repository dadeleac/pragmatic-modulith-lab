# Pragmatic Modulith Lab

An executable .NET 10 architecture lab for exploring modular-monolith trade-offs with Aspire, PostgreSQL, EF Core, CQRS, vertical slices, and pragmatic Clean Architecture.

[Leer en español](README.es.md)

> This repository is a learning environment, not a production template. Its purpose is to make architectural choices visible, executable, testable, and open to criticism.

> **Experimental branch:** this checkout uses Dapper only for the informational enrollment list. EF Core still owns every write path. The selected baseline remains `lab/05-cross-schema-reads`; this branch is preserved for comparison and is not intended to merge into `main`.

## Current baseline: Lab 05 — EF versus Dapper cross-schema reads

The fictional **Academy** application now contains four autonomous modules:

- **Courses**, introduced by `v0.1.0`, owns courses and atomically reserves seats;
- **Learners**, introduced by `v0.2.0`, owns learner registration and existence checks;
- **Enrollments**, introduced by `v0.3.0`, enrolls an existing learner in an existing course;
- **Notifications**, introduced by `v0.4.0`, records an internal notification eventually.

`EnrollLearner` atomically reserves a seat, inserts Enrollment, and inserts a typed notification outbox message. `201 Created` depends only on that business transaction. A background dispatcher later calls Notifications through its Contracts interface; delivery failure cannot roll back a confirmed Enrollment.

`GET /api/enrollments` now returns a deterministic, paged Enrollment projection enriched from the Learners and Courses schemas. The baseline uses an internal EF Core read-only context; `experiment/05-dapper-cross-schema-reads` preserves the same behavior with one Dapper statement.

Courses, Learners, and Enrollments use pragmatic Clean Architecture; Notifications deliberately compares a smaller n-layer structure. There is no mediator, broker, generic event bus, generic outbox framework, generic repository, custom unit of work, or production `Common`/`BuildingBlocks` project.

## Run it

Prerequisites:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0);
- a running Docker-compatible container runtime.

```bash
dotnet tool restore
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "choose-a-local-secret"
dotnet run --project src/Academy.AppHost
```

The dispatcher polls every five seconds by default. Override that Aspire setting when a different local cadence is useful:

```bash
dotnet run --project src/Academy.AppHost -- \
  --NotificationDispatcherPollingInterval=00:00:02
```

The PostgreSQL password is an Aspire secret parameter. It is intentionally not stored in `appsettings.json`, source code, or the repository. Integration tests supply an ephemeral value. The local Aspire dashboard allows anonymous access, so it does not ask for a browser token. The API always uses `http://localhost:5065`; starting a second copy while that port is occupied fails explicitly.

Open the Aspire dashboard URL printed in the terminal. It shows PostgreSQL, pgWeb, `courses-migrations`, `learners-migrations`, `enrollments-migrations`, `notifications-migrations`, and the API. Each migration resource waits for PostgreSQL; the API waits for all four before starting. Its root redirects to Scalar.

No data is seeded and PostgreSQL has no persistent volume. Create the examples from Scalar:

```http
POST /api/courses
Content-Type: application/json

{
  "code": "net-101",
  "title": "Pragmatic Architecture",
  "capacity": 30
}
```

```http
POST /api/learners
Content-Type: application/json

{
  "email": "Ada.Lovelace@Example.com",
  "name": "Ada Lovelace"
}
```

Both return `201 Created` with a UUID v7 identifier and a resource `Location`. Course codes are normalized to uppercase; learner emails are normalized to lowercase.

Use those identifiers to execute the business operation:

```http
POST /api/enrollments
Content-Type: application/json

{
  "learnerId": "<learner-id>",
  "courseId": "<course-id>"
}
```

It returns `201 Created` with the Enrollment DTO and `/api/enrollments/<enrollment-id>` in `Location`, without waiting for Notifications. Query `GET /api/notifications/enrollments/<enrollment-id>` until it changes from `404` to `200`. The [Lab 04 guided tour](docs/guided-tours/04-notifications-outbox.md) includes the complete flow, storage inspection, idempotency proof, and comparison with `experiment/04-direct-post-commit`.

Read enriched enrollments without waiting for Notifications:

```http
GET /api/enrollments?page=1&pageSize=20
```

The [Lab 05 guided tour](docs/guided-tours/05-ef-vs-dapper-cross-schema-reads.md) shows how to compare the two EF commands with the single-statement Dapper experiment in Aspire traces.

## Architecture

The API composes four independent modules. Each implementation owns its Contracts project, PostgreSQL schema, and migration history. Enrollments consumes only Courses.Contracts, Learners.Contracts, and Notifications.Contracts.

```mermaid
flowchart LR
    Api["Academy.Api<br/>composition root"] --> Courses["Academy.Courses"]
    Api --> Learners["Academy.Learners"]
    Api --> Enrollments["Academy.Enrollments"]
    Api --> Notifications["Academy.Notifications"]
    Enrollments --> Database["Academy.Database<br/>shared session"]
    Courses --> Database
    Learners --> Database
    Courses --> CoursesContracts["Courses.Contracts"]
    Learners --> LearnersContracts["Learners.Contracts"]
    Enrollments --> CoursesContracts
    Enrollments --> LearnersContracts
    Enrollments --> NotificationsContracts["Notifications.Contracts"]
    Notifications --> NotificationsContracts
    Courses --> CoursesSchema["courses schema"]
    Learners --> LearnersSchema["learners schema"]
    Enrollments --> EnrollmentsSchema["enrollments schema"]
    Enrollments -. "informational read projection" .-> CoursesSchema
    Enrollments -. "informational read projection" .-> LearnersSchema
    Notifications --> NotificationsSchema["notifications schema"]
```

Courses, Learners, and Enrollments use **pragmatic Clean Architecture** organized around use cases and vertical slices. Ports and adapters appear only at real external boundaries.

```text
Presentation ──► Application ──► Domain
                       ▲
                       │
                Infrastructure
```

Courses and Learners remain pragmatic two-project modules. Enrollments demonstrates a project per layer:

```text
Academy.{Module}.Contracts/
Academy.{Module}/
├── Domain/
├── Application/{UseCase}/
├── Infrastructure/Persistence/
├── Presentation/
└── {Module}Module.cs

Academy.Enrollments.Contracts/
Academy.Enrollments.Domain/
Academy.Enrollments.Application/
Academy.Enrollments.Infrastructure/
Academy.Enrollments.Presentation/
Academy.Enrollments/
```

Contracts is the only surface intended for future cross-module consumers. Persistence ports such as `ICreateCoursePersistence` and `IRegisterLearnerPersistence` remain in the Application layer that requires them; they are not public module contracts.

Notifications instead uses one implementation project with concrete n-layers:

```text
Presentation ──► Services ──► Data
                       │
                       └──► Contracts
```

It has no artificial Domain/Application split or repository port. `NotificationService` implements `IEnrollmentNotifications` because Enrollments is a real cross-module consumer.

### CQRS through direct use-case invocation

Commands and queries have separate use cases and persistence paths. Controllers invoke concrete classes directly, for example:

- `CreateCourseUseCase.ExecuteAsync(...)`;
- `RegisterLearnerUseCase.ExecuteAsync(...)`;
- `GetLearnerByIdUseCase.ExecuteAsync(...)`;
- `ListLearnersUseCase.ExecuteAsync(...)`.

The baseline intentionally has no generic application pipeline; the transaction runner is a local adapter for Enrollments, not a pipeline or mediator.

### Database ownership

| Module | Runtime context | Schema | Migration history | Unique invariant |
|---|---|---|---|---|
| Courses | `CoursesDbContext` | `courses` | `courses.__ef_migrations_history` | `ux_courses_code` |
| Learners | `LearnersDbContext` | `learners` | `learners.__ef_migrations_history` | `ux_learners_email` |
| Enrollments | `EnrollmentsDbContext` | `enrollments` | `enrollments.__ef_migrations_history` | `ux_enrollments_learner_id_course_id`; read index `ix_enrollments_enrolled_at_utc_id` |
| Notifications | `NotificationsDbContext` | `notifications` | `notifications.__ef_migrations_history` | `ux_notifications_source_message_id`, `ux_notifications_enrollment_id` |

Each module has its own Aspire EF migration resource and applies only its own migrations. The API never migrates or calls `EnsureCreated`.

### Business transaction versus later effect

```mermaid
flowchart LR
    Direct["Direct post-commit call"] --> Ambiguous["500 after commit<br/>or silent loss"]
    Request["POST Enrollment"] --> Acid["seat + Enrollment + typed outbox<br/>one ACID transaction"]
    Acid --> Created["201 Created"]
    Acid --> Dispatcher["background dispatcher"]
    Dispatcher --> Idempotent["idempotent Notification"]
```

| Alternative | HTTP response | Risk | Cost |
|---|---|---|---|
| Direct call | May return 500 after commit | Ambiguous retry | Low |
| Catch and continue | 201 | Silent loss | Very low |
| Include Notifications in the transaction | ACID | Coupling; does not cover external effects | Medium |
| Typed outbox | 201 + eventual | Delay and controlled duplicates | High |

The typed outbox is the selected Lab 04 trade-off, not a universal recommendation. It adds a table, dispatcher, retry state, idempotency, observability, eventual-consistency tests, and recurring database polling. The production interval defaults to five seconds and is configurable; integration alone uses 50 milliseconds. Retry attempts are unlimited and only their progressive delay is capped at five minutes. The current implementation intentionally omits dead letters, manual replay, retention, parallel dispatch, and optimized multi-replica coordination.

The shared `Academy.Database` project contains only the scoped Npgsql connection and `DatabaseSession`. It does not contain domain abstractions, repositories, or module models. No foreign keys cross schemas: existence is checked through the owning module, preserving independent migrations at the cost of physical cross-module referential integrity.

The manually registered contexts retain Aspire health checks, Npgsql tracing, metrics, and logging through explicit enrichment. Implicit retries are disabled because the multi-context transaction has an explicit boundary. If retries are desired, they must wrap the complete transaction.

For direct `dotnet ef` execution, set `ACADEMY_DESIGNTIME_CONNECTION` to a local PostgreSQL connection string. The design-time factories have no password fallback.

### Deliberately bounded email handling

Learners treats email as a system-owned natural identifier: it trims and lowercases one syntactically valid mailbox address, rejects display-name forms, and limits it to 254 characters. The named PostgreSQL unique index is the concurrency-safe authority. This is a pragmatic business rule for the lab, not a claim to validate every RFC form or email deliverability.

Purely informational reads may query several schemas inside the owning use case's Infrastructure adapter. Reads that condition a write or protect an invariant must use the owning module's public contract and preferably an atomic read-and-modify capability. The EF enrollment reader deliberately performs count and items as two no-tracking statements, so concurrent writes can make them observe different moments. `ExcludeFromMigrations` prevents ownership but not physical mapping drift, and the use-case-specific context must not grow into a global read context. PostgreSQL views remain deferred until repeated SQL, a database contract, or deployment pressure makes them useful.

## Verify it

```bash
dotnet tool restore
dotnet restore Academy.slnx
dotnet format Academy.slnx --verify-no-changes --no-restore
dotnet build Academy.slnx -c Release --no-restore
dotnet test Academy.slnx -c Release --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Courses/Academy.Courses/Academy.Courses.csproj \
  --context Academy.Courses.Infrastructure.Persistence.CoursesDbContext \
  --configuration Release \
  --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Learners/Academy.Learners/Academy.Learners.csproj \
  --context Academy.Learners.Infrastructure.Persistence.LearnersDbContext \
  --configuration Release \
  --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Enrollments/Academy.Enrollments.Infrastructure/Academy.Enrollments.Infrastructure.csproj \
  --context Academy.Enrollments.Infrastructure.Persistence.EnrollmentsDbContext \
  --configuration Release \
  --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Notifications/Academy.Notifications/Academy.Notifications.csproj \
  --context Academy.Notifications.Data.NotificationsDbContext \
  --configuration Release \
  --no-build
```

`/health` and `/alive` are intentionally exposed only in Development. The integration suite also verifies owned Notifications storage, eventual delivery, processed outbox state, timestamp fidelity, and idempotent redelivery against real PostgreSQL.

The test suite contains domain and use-case unit tests, reusable architecture rules with module-specific tests, and closed-box Aspire integration tests against disposable PostgreSQL.

## Documentation

- [Lab 01 guided tour](docs/guided-tours/01-walking-skeleton.md) — tag `v0.1.0`
- [Lab 02 guided tour](docs/guided-tours/02-learners-second-module.md) — tag `v0.2.0`
- [Lab 03 guided tour](docs/guided-tours/03-enrollments-acid.md) — tag `v0.3.0`
- [Lab 04 guided tour](docs/guided-tours/04-notifications-outbox.md) — tag `v0.4.0`
- [Lab 05 guided tour](docs/guided-tours/05-ef-vs-dapper-cross-schema-reads.md) — tag `v0.5.0`
- [Recorridos guiados en español](docs/es/guided-tours/)
- [Architecture decision records](docs/adr/)

## Roadmap

| Release | Experiment |
|---|---|
| `v0.1.0` | Courses walking skeleton |
| `v0.2.0` | Learners: second autonomous Contracts + implementation module |
| `v0.3.0` | Enrollments: project per layer and cross-module writes |
| `v0.4.0` | Notifications: simple n-layer auxiliary module and post-commit effects |
| `v0.5.0` | Cross-schema read models and query alternatives |


## License

[MIT](LICENSE)
