# Pragmatic Modulith Lab

An executable .NET 10 architecture lab for exploring modular-monolith trade-offs with Aspire, PostgreSQL, EF Core, CQRS, vertical slices, and pragmatic Clean Architecture.

[Leer en español](README.es.md)

> This repository is a learning environment, not a production template. Its purpose is to make architectural choices visible, executable, testable, and open to criticism.

## Lab 01: walking skeleton

The first release implements one complete vertical slice in the fictional **Academy** domain:

- create a course;
- get a course by identifier;
- list courses with bounded pagination;
- normalize and protect course codes with a named unique index;
- return consistent Problem Details;
- observe requests, traces, health checks, migrations, PostgreSQL, and pgWeb through Aspire.

The application deliberately uses concrete use-case classes. Lab 01 has no generic dispatcher, generic repository, or custom unit of work; later labs can compare those alternatives when there is a measured problem to solve.

## Run it

Prerequisites:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0);
- a running Docker-compatible container runtime.

```bash
dotnet tool restore
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "choose-a-local-secret"
dotnet run --project src/Academy.AppHost
```

The PostgreSQL password is an Aspire secret parameter. It is intentionally not stored in
`appsettings.json`, source code, or the repository. Integration tests supply an ephemeral value.
The local Aspire dashboard allows anonymous access, so it does not ask for a browser token. The API
always uses `http://localhost:5065`; starting a second copy while that port is occupied fails explicitly.

Open the Aspire dashboard URL printed in the terminal. From there:

1. open the `api` endpoint;
2. the API root redirects to Scalar;
3. create the first course with `POST /api/courses`.

No data is seeded. The guided interaction creates everything it needs, and PostgreSQL has no persistent volume.

Example request:

```json
{
  "code": "net-101",
  "title": "Pragmatic Architecture"
}
```

The response is `201 Created`; the returned code is normalized to `NET-101`, and `Location` points to the course resource.

## Architecture

Each business module follows a **pragmatic Clean Architecture**. Application behavior is organized around use cases and vertical slices. Ports and adapters appear only at real external boundaries.

```mermaid
flowchart LR
    Host["Academy.Api<br/>composition root"] --> Bootstrap["CoursesModule"]
    Bootstrap --> Presentation
    Presentation --> Application
    Application --> Domain
    Application --> Contracts
    Infrastructure --> Application
    Infrastructure --> Domain
    Future["Future modules"] --> Contracts
```

The `Courses` implementation uses one project with layer boundaries enforced by architecture tests:

```text
Academy.Courses/
├── Domain/
├── Application/
│   ├── CreateCourse/
│   ├── GetCourseById/
│   └── ListCourses/
├── Infrastructure/Persistence/
├── Presentation/
└── CoursesModule.cs
```

`Academy.Courses.Contracts` is the module's public cross-module surface. Public CLR types in the implementation assembly are not cross-module contracts; future modules are allowed to reference only the Contracts project.

### CQRS through direct use-case invocation

Commands and queries have separate use cases and persistence paths:

- `CreateCourseUseCase.ExecuteAsync(CreateCourseCommand, ...)`;
- `GetCourseByIdUseCase.ExecuteAsync(GetCourseByIdQuery, ...)`;
- `ListCoursesUseCase.ExecuteAsync(ListCoursesQuery, ...)`.

Controllers invoke these concrete classes directly. Interfaces exist only where Application must invert a real dependency, such as `ICreateCoursePersistence`. This baseline intentionally has no generic application pipeline; a later lab can measure the cost and benefit of adding one, including a mediator-based option.

### Database ownership

The module owns `CoursesDbContext`, the `courses` PostgreSQL schema, its migration, and `courses.__ef_migrations_history`. Aspire runs EF migrations as a separate resource and the API waits for that resource to complete. The web process never calls `EnsureCreated` or `Database.Migrate`.

With only one context, the repository does not pretend to have resolved the multi-context unit-of-work or centralized-migration debate. Those alternatives become executable experiments only after a second context exists.

For normal execution, Aspire provides the database connection to the migration resource. If you
run `dotnet ef` directly, set `ACADEMY_DESIGNTIME_CONNECTION` in your shell to a local PostgreSQL
connection string; the design-time factory has no password fallback.

The list use case deliberately performs a count and an item projection as separate no-tracking
queries. Under concurrent writes, those two reads can observe different moments; a later lab can
compare this behavior with a read model or a stronger consistency boundary.

The Aspire EF migration resource currently requires a preview integration package while the rest of Aspire remains on stable 13.4.6. This is recorded as an explicit dependency risk, not hidden as implementation detail.

## Verify it

```bash
dotnet tool restore
dotnet restore Academy.slnx
dotnet build Academy.slnx -c Release --no-restore
dotnet test Academy.slnx -c Release --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Courses/Academy.Courses \
  --configuration Release \
  --no-build
```

`/health` and `/alive` are intentionally exposed only in the Development environment in this lab.

The test suite contains:

- domain and use-case unit tests;
- ArchUnitNET dependency rules;
- closed-box Aspire integration tests against disposable PostgreSQL;
- migration, schema, OpenAPI, Scalar, validation, conflict, and not-found checks.

## Documentation

- [Lab 01 guided tour](docs/guided-tours/01-walking-skeleton.md)
- [Recorrido guiado del Lab 01](docs/es/guided-tours/01-walking-skeleton.md)
- [Architecture decision records](docs/adr/)

## Roadmap

| Release | Experiment |
|---|---|
| `v0.1.0` | Courses walking skeleton |
| `v0.2.0` | Learners: second Contracts + single-implementation module |
| `v0.3.0` | Enrollments: project per layer and cross-module writes |
| `v0.4.0` | Notifications: simple n-layer auxiliary module and post-commit effects |
| `v0.5.0` | Cross-schema read models and query alternatives |

Competing database-context and application-pipeline approaches will live in frozen `experiment/*` branches. Only one baseline belongs on `main` at a time.

## License

[MIT](LICENSE)
