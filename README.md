# Pragmatic Modulith Lab

An executable .NET 10 architecture lab for exploring modular-monolith trade-offs with Aspire, PostgreSQL, EF Core, CQRS, vertical slices, and pragmatic Clean Architecture.

[Leer en español](README.es.md)

> This repository is a learning environment, not a production template. Its purpose is to make architectural choices visible, executable, testable, and open to criticism.

## Current baseline: Lab 02

The fictional **Academy** application now contains two autonomous business modules:

- **Courses**, introduced by `v0.1.0`, creates, gets, and lists courses;
- **Learners**, introduced by `v0.2.0`, registers, gets, and lists learners.

Lab 02 is intentionally not an inter-module use case. It tests whether the first module's structure can be repeated, whether two real compiler boundaries remain independent, and what a second module-owned `DbContext` changes operationally. Cross-module transactions remain deferred until Enrollments creates a reason to implement them.

Both modules use concrete use-case classes. There is no generic dispatcher, generic repository, custom unit of work, or production `Common`/`BuildingBlocks` project. The repeated structural rules are shared only inside architecture tests.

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

Open the Aspire dashboard URL printed in the terminal. It shows PostgreSQL, pgWeb, two migration resources, and the API. Open the `api` endpoint; the root redirects to Scalar.

No data is seeded and PostgreSQL has no persistent volume. Create the examples from Scalar:

```http
POST /api/courses
Content-Type: application/json

{
  "code": "net-101",
  "title": "Pragmatic Architecture"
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

## Architecture

The API composes two independent modules. Each implementation owns its Contracts project and PostgreSQL schema, but neither module references the other.

```mermaid
flowchart LR
    Api["Academy.Api<br/>composition root"] --> Courses["Academy.Courses"]
    Api --> Learners["Academy.Learners"]
    Courses --> CoursesContracts["Courses.Contracts"]
    Learners --> LearnersContracts["Learners.Contracts"]
    Courses --> CoursesSchema["courses schema"]
    Learners --> LearnersSchema["learners schema"]
```

Inside each implementation project, **pragmatic Clean Architecture** is organized around use cases and vertical slices. Ports and adapters appear only at real external boundaries.

```text
Presentation ──► Application ──► Domain
                       ▲
                       │
                Infrastructure
```

Each module uses the same two-project shape:

```text
Academy.{Module}.Contracts/
Academy.{Module}/
├── Domain/
├── Application/{UseCase}/
├── Infrastructure/Persistence/
├── Presentation/
└── {Module}Module.cs
```

Contracts is the only surface intended for future cross-module consumers. Persistence ports such as `ICreateCoursePersistence` and `IRegisterLearnerPersistence` remain in the Application layer that requires them; they are not public module contracts.

### CQRS through direct use-case invocation

Commands and queries have separate use cases and persistence paths. Controllers invoke concrete classes directly, for example:

- `CreateCourseUseCase.ExecuteAsync(...)`;
- `RegisterLearnerUseCase.ExecuteAsync(...)`;
- `GetLearnerByIdUseCase.ExecuteAsync(...)`;
- `ListLearnersUseCase.ExecuteAsync(...)`.

This baseline intentionally has no generic application pipeline. A later lab can measure the cost and benefit of explicit code, decorators, a generic use-case interface, or a mediator-based option.

### Database ownership

| Module | Runtime context | Schema | Migration history | Unique invariant |
|---|---|---|---|---|
| Courses | `CoursesDbContext` | `courses` | `courses.__ef_migrations_history` | `ux_courses_code` |
| Learners | `LearnersDbContext` | `learners` | `learners.__ef_migrations_history` | `ux_learners_email` |

Aspire runs `courses-migrations` and `learners-migrations` as separate resources after PostgreSQL becomes available. They can run independently, and the API waits for both to complete. The web process never calls `EnsureCreated` or `Database.Migrate()`.

Two contexts now exist, but no use case participates in both. Lab 02 therefore exposes decentralized migration operation and real data ownership, not cross-context atomicity. The single-context, decentralized-context, and centralized-migration alternatives remain deferred until Enrollments provides an executable cross-module write.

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
```

`/health` and `/alive` are intentionally exposed only in the Development environment in this lab.

The test suite contains domain and use-case unit tests, reusable architecture rules with module-specific tests, and closed-box Aspire integration tests against disposable PostgreSQL.

## Documentation

- [Lab 01 guided tour](docs/guided-tours/01-walking-skeleton.md)
- [Lab 02 guided tour](docs/guided-tours/02-learners-second-module.md)
- [Recorrido guiado del Lab 01](docs/es/guided-tours/01-walking-skeleton.md)
- [Recorrido guiado del Lab 02](docs/es/guided-tours/02-learners-second-module.md)
- [Architecture decision records](docs/adr/)

## Roadmap

| Release | Experiment |
|---|---|
| `v0.1.0` | Courses walking skeleton |
| `v0.2.0` | Learners: second autonomous Contracts + implementation module |
| `v0.3.0` | Enrollments: project per layer and cross-module writes |
| `v0.4.0` | Notifications: simple n-layer auxiliary module and post-commit effects |
| `v0.5.0` | Cross-schema read models and query alternatives |

Competing database-context and application-pipeline approaches will live in frozen `experiment/*` branches. Only one baseline belongs on `main` at a time.

## License

[MIT](LICENSE)
