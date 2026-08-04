# Pragmatic Modulith Lab

An executable .NET 10 architecture lab for exploring modular-monolith trade-offs with Aspire, PostgreSQL, EF Core, CQRS, vertical slices, and pragmatic Clean Architecture.

[Leer en español](README.es.md)

> This repository is a learning environment, not a production template. Its purpose is to make architectural choices visible, executable, testable, and open to criticism.

## Current baseline: Lab 03 — ACID across module boundaries

The fictional **Academy** application now contains three autonomous business modules:

- **Courses**, introduced by `v0.1.0`, owns courses and atomically reserves seats;
- **Learners**, introduced by `v0.2.0`, owns learner registration and existence checks;
- **Enrollments**, introduced by `v0.3.0`, enrolls an existing learner in an existing course.

`EnrollLearner` coordinates three independent `DbContext` instances through one scoped PostgreSQL connection and transaction. Each module writes only its own data, and communication between modules uses Contracts. A failed reservation or enrollment rolls back the complete transaction.

All modules use concrete use-case classes. There is no generic dispatcher, generic repository, custom unit of work, or production `Common`/`BuildingBlocks` project. The repeated structural rules are shared only inside architecture tests.

## Run it

Prerequisites:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0);
- a running Docker-compatible container runtime.

```bash
dotnet tool restore
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "choose-a-local-secret"
dotnet run --project src/Academy.AppHost
```

The PostgreSQL password is an Aspire secret parameter. It is intentionally not stored in `appsettings.json`, source code, or the repository. Integration tests supply an ephemeral value. The local Aspire dashboard allows anonymous access, so it does not ask for a browser token. The API always uses `http://localhost:5065`; starting a second copy while that port is occupied fails explicitly.

Open the Aspire dashboard URL printed in the terminal. It shows PostgreSQL, pgWeb, `courses-migrations`, `learners-migrations`, `enrollments-migrations`, and the API. Each migration resource waits for PostgreSQL; the API waits for all three before starting. Its root redirects to Scalar.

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

Use those identifiers to execute the Lab 03 operation:

```http
POST /api/enrollments
Content-Type: application/json

{
  "learnerId": "<learner-id>",
  "courseId": "<course-id>"
}
```

It returns `201 Created` with the Enrollment DTO and `/api/enrollments/<enrollment-id>` in `Location`. The [Lab 03 guided tour](docs/guided-tours/03-enrollments-acid.md) follows that resource, demonstrates duplicate rollback, and checks the remaining course seats.

## Architecture

The API composes three independent modules. Each implementation owns its Contracts project, PostgreSQL schema, and migration history. Enrollments consumes only Courses.Contracts and Learners.Contracts.

```mermaid
flowchart LR
    Api["Academy.Api<br/>composition root"] --> Courses["Academy.Courses"]
    Api --> Learners["Academy.Learners"]
    Api --> Enrollments["Academy.Enrollments"]
    Enrollments --> Database["Academy.Database<br/>shared session"]
    Courses --> Database
    Learners --> Database
    Courses --> CoursesContracts["Courses.Contracts"]
    Learners --> LearnersContracts["Learners.Contracts"]
    Enrollments --> CoursesContracts
    Enrollments --> LearnersContracts
    Courses --> CoursesSchema["courses schema"]
    Learners --> LearnersSchema["learners schema"]
    Enrollments --> EnrollmentsSchema["enrollments schema"]
```

Inside each implementation project, **pragmatic Clean Architecture** is organized around use cases and vertical slices. Ports and adapters appear only at real external boundaries.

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
| Enrollments | `EnrollmentsDbContext` | `enrollments` | `enrollments.__ef_migrations_history` | `ux_enrollments_learner_id_course_id` |

Each module has its own Aspire EF migration resource and applies only its own migrations. The API never migrates or calls `EnsureCreated`.

The shared `Academy.Database` project contains only the scoped Npgsql connection and `DatabaseSession`. It does not contain domain abstractions, repositories, or module models. No foreign keys cross schemas: existence is checked through the owning module, preserving independent migrations at the cost of physical cross-module referential integrity.

The manually registered contexts retain Aspire health checks, Npgsql tracing, metrics, and logging through explicit enrichment. Implicit retries are disabled because the multi-context transaction has an explicit boundary. If retries are desired, they must wrap the complete transaction.

For direct `dotnet ef` execution, set `ACADEMY_DESIGNTIME_CONNECTION` to a local PostgreSQL connection string. The design-time factories have no password fallback.

### Deliberately bounded email handling

Learners treats email as a system-owned natural identifier: it trims and lowercases one syntactically valid mailbox address, rejects display-name forms, and limits it to 254 characters. The named PostgreSQL unique index is the concurrency-safe authority. This is a pragmatic business rule for the lab, not a claim to validate every RFC form or email deliverability.

List use cases deliberately perform a count and an item projection as separate no-tracking queries. Under concurrent writes, those reads can observe different moments; a later lab can compare this behavior with a read model or a stronger consistency boundary.

## Verify it

```bash
dotnet tool restore
dotnet restore Academy.slnx
dotnet format Academy.slnx --verify-no-changes --no-restore
dotnet build Academy.slnx -c Release --no-restore
dotnet test Academy.slnx -c Release --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Courses/Academy.Courses \
  --configuration Release \
  --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Learners/Academy.Learners \
  --configuration Release \
  --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Enrollments/Academy.Enrollments.Infrastructure \
  --configuration Release \
  --no-build
```

`/health` and `/alive` are intentionally exposed only in the Development environment in this lab. The integration suite verifies atomic reservation, duplicate rollback, concurrent last-seat competition, and exact POST/GET enrollment DTO equality.

The test suite contains domain and use-case unit tests, reusable architecture rules with module-specific tests, and closed-box Aspire integration tests against disposable PostgreSQL.

## Documentation

- [Lab 01 guided tour](docs/guided-tours/01-walking-skeleton.md) — tag `v0.1.0`
- [Lab 02 guided tour](docs/guided-tours/02-learners-second-module.md) — tag `v0.2.0`
- [Lab 03 guided tour](docs/guided-tours/03-enrollments-acid.md)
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
