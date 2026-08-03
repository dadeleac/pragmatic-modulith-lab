# Lab 02 guided tour — a second autonomous module

This tour takes approximately 20 minutes. It starts from the Lab 01 baseline and examines what becomes observable when Learners adds a second module, schema, and `DbContext` without adding an inter-module use case.

## 1. Start the expanded topology

With a Docker-compatible runtime running, execute:

```bash
dotnet tool restore
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "choose-a-local-secret"
dotnet run --project src/Academy.AppHost
```

Open the Aspire dashboard URL printed in the terminal. The resource graph now shows:

- `postgres` and the logical `academy` database;
- `pgweb`;
- `courses-migrations`;
- `learners-migrations`;
- `api`.

Both migration resources wait for PostgreSQL and can finish independently. The API waits for both. This ordering makes the module-owned migration strategy visible without running migrations inside the web process.

## 2. Exercise two independent flows

Open the API endpoint and use Scalar to create a course as in Lab 01. Then execute:

```http
POST /api/learners
Content-Type: application/json

{
  "email": "Ada.Lovelace@Example.com",
  "name": "  Ada  Lovelace  "
}
```

Inspect the response:

- status is `201 Created`;
- email is `ada.lovelace@example.com`;
- outer name whitespace is removed while the inner spacing is preserved;
- identifier is UUID v7;
- `registeredAtUtc` is UTC;
- `Location` points to `GET /api/learners/{id}`.

Follow `Location`, then call `GET /api/learners?page=1&pageSize=20`. Neither operation reads Courses.

## 3. Test the database-backed invariant

Register the same email using different casing. Application normalizes both inputs, and PostgreSQL's named `ux_learners_email` index remains the concurrency-safe authority. The adapter translates only that constraint into `409` Problem Details.

Try a malformed email, a display-name form such as `Ada <ada@example.com>`, and a random learner identifier. Compare request validation, domain validation, and not-found responses. Every Problem Details response includes a trace identifier.

## 4. Inspect ownership rather than assuming it

Open pgWeb and compare:

- `courses.courses` and `courses.__ef_migrations_history`;
- `learners.learners` and `learners.__ef_migrations_history`.

Both schemas live in the same ACID database, but each runtime context can only model its own data. At this point no transaction needs both contexts, so there is no coordinator to inspect.

## 5. Follow learner registration through the module

```mermaid
sequenceDiagram
    participant Client
    participant Controller as LearnersController
    participant UseCase as RegisterLearnerUseCase
    participant Domain as Learner
    participant Port as IRegisterLearnerPersistence
    participant Adapter as EfLearnersPersistence
    participant DB as PostgreSQL

    Client->>Controller: POST /api/learners
    Controller->>UseCase: ExecuteAsync(command)
    UseCase->>Domain: Register(id, email, name, time)
    UseCase->>Port: TryAddAsync(learner)
    Port->>Adapter: EF adapter
    Adapter->>DB: INSERT + SaveChanges
    DB-->>Adapter: row or named unique violation
    Adapter-->>UseCase: added / conflict
    UseCase-->>Controller: LearnerDto
    Controller-->>Client: 201 + Location
```

The shape resembles Courses on purpose. Production code remains explicit in each module; only the repeated structural assertions are reused by `Academy.ArchitectureTests`.

## 6. Prove the compiler boundary

Temporarily add a project reference from Learners to `Academy.Courses` or use a Course implementation type from a Learners namespace. Run:

```bash
dotnet test tests/Academy.ArchitectureTests
```

The inter-module rule should fail. A future consumer may reference a module's Contracts project, but Lab 02 deliberately has no such dependency. Revert the experiment afterwards.

## 7. Compare what the second context proves

Lab 02 proves that module-owned contexts and migration histories can operate independently in one deployment. It does not prove how to make one use case atomic across both contexts. That requires Enrollments and a failure test placed between two writes.

## 8. Questions for discussion

- Which repeated production code is useful evidence, and which duplication already causes friction?
- Does a shared test helper clarify the rule or hide it?
- Is an email a suitable natural identifier for this bounded context?
- What operational cost appears with two migration resources? What would twelve look like?
- Which facts are still missing before selecting a multi-context unit-of-work strategy?
