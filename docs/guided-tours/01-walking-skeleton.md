# Lab 01 guided tour — walking skeleton

This tour takes approximately 15 minutes. It starts with the running behavior and then follows one request through the code.

It describes the exact `v0.1.0` baseline. On a later tag the topology may contain additional module resources; check out `v0.1.0` to reproduce the original graph unchanged.

## 1. Start the topology

Make sure a Docker-compatible runtime is running, then execute:

```bash
dotnet tool restore
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "choose-a-local-secret"
dotnet run --project src/Academy.AppHost
```

The PostgreSQL password stays in user secrets. The local Aspire dashboard allows anonymous access,
and the API is always available at `http://localhost:5065`. In this lab, `/health` and `/alive` are
development-only endpoints.

Open the Aspire dashboard URL printed in the terminal. The resource graph should show:

- `postgres` and its logical `academy` database;
- `pgweb`;
- `courses-migrations`;
- `api`.

Notice that the API waits for `courses-migrations`, and migrations wait for the database. Removing that ordering is a useful failure experiment.

## 2. Create the first data from Scalar

Open the API endpoint from Aspire. Its root redirects to `/scalar`.

Execute `POST /api/courses`:

```json
{
  "code": "net-101",
  "title": "Pragmatic Architecture"
}
```

Inspect the response:

- status is `201 Created`;
- code is normalized to `NET-101`;
- identifier is UUID v7;
- `createdAtUtc` is UTC;
- `Location` points to `GET /api/courses/{id}`.

Use that URL and then `GET /api/courses?page=1&pageSize=20` to complete the write/read flow.

## 3. Exercise failure behavior

Send the same code again using different casing. PostgreSQL's named unique index protects the race-safe invariant, Infrastructure translates that exact index, and the API returns `409` Problem Details.

Try an invalid two-character code and a random course identifier. Compare the `400` and `404` bodies. Each response includes a stable problem type and the current trace identifier.

## 4. Observe instead of infer

Return to Aspire:

- inspect API structured logs;
- find the request duration and trace identifier;
- open the distributed trace;
- browse `courses.courses` and `courses.__ef_migrations_history` through pgWeb.

Request and response bodies are deliberately absent from logs.

## 5. Follow the create request through the code

```mermaid
sequenceDiagram
    participant Client
    participant Controller as CoursesController
    participant UseCase as CreateCourseUseCase
    participant Domain as Course
    participant Port as ICreateCoursePersistence
    participant Adapter as EfCoursesPersistence
    participant DB as PostgreSQL

    Client->>Controller: POST /api/courses
    Controller->>UseCase: ExecuteAsync(command)
    UseCase->>Domain: Create(id, code, title, time)
    UseCase->>Port: CreateAsync(course)
    Port->>Adapter: EF adapter
    Adapter->>DB: INSERT + SaveChanges
    DB-->>Adapter: committed row
    Adapter-->>UseCase: created
    UseCase-->>Controller: CourseDto
    Controller-->>Client: 201 + Location
```

1. `CoursesController` maps HTTP input to `CreateCourseCommand`.
2. It calls `CreateCourseUseCase.ExecuteAsync` directly.
3. The use case obtains time, creates a UUID v7, and delegates invariants to `Course.Create`.
4. Application calls `ICreateCoursePersistence`, its real output port.
5. `EfCoursesPersistence` adds the entity and calls `SaveChangesAsync` once.
6. A duplicate named index becomes a use-case conflict instead of leaking `PostgresException` into Application.

There is no hidden dispatcher in this path. A later lab may compare this direct call with other dispatching options.

## 6. Break a boundary safely

Temporarily add an EF dependency in an Application namespace or reference a Presentation type from Domain. Run:

```bash
dotnet test tests/Academy.ArchitectureTests
```

The relevant ArchUnitNET rule should fail. Revert the experiment afterwards.

## 7. Questions for discussion

- Is a concrete use case still comfortable once five cross-cutting concerns appear?
- Which concern belongs to HTTP middleware, and which really belongs around Application behavior?
- Does a port describe a technological boundary or merely make mocking convenient?
- What new failure modes appear when one use case has two DbContexts?
- Which migration alternative can be tested only after that second context exists?
