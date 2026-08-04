# Lab 03 guided tour — ACID across module boundaries

This tour follows the implemented `EnrollLearner` flow and its operational boundary.

## Start the topology

```bash
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "choose-a-local-secret"
dotnet run --project src/Academy.AppHost
```

Aspire shows `postgres`, `pgweb`, `courses-migrations`, `learners-migrations`, `enrollments-migrations`, and `api`. Each migration resource waits for PostgreSQL and the API waits for all three before it becomes healthy.

## Create the owned data

Create a learner and a course with explicit capacity:

```http
POST /api/courses
Content-Type: application/json

{"code":"NET-101","title":"Pragmatic Architecture","capacity":2}
```

```http
POST /api/learners
Content-Type: application/json

{"email":"ada@example.test","name":"Ada Lovelace"}
```

The two modules own their writes. Enrollments does not access either module's tables or `DbContext`.

Copy the `id` returned by each request and execute the Lab 03 use case:

```http
POST /api/enrollments
Content-Type: application/json

{
  "learnerId": "<learner-id>",
  "courseId": "<course-id>"
}
```

The response is `201 Created`. Its body is the new Enrollment and its `Location` header is `/api/enrollments/<enrollment-id>`. Follow that location and compare the complete DTO:

```http
GET /api/enrollments/<enrollment-id>
```

Then inspect the course:

```http
GET /api/courses/<course-id>
```

`availableSeats` is now `1`. Repeat the same `POST /api/enrollments`: the named unique constraint produces `409 Conflict` with type `urn:academy:problems:duplicate-enrollment`. Read the course again; `availableSeats` remains `1` because the reservation made by the duplicate request was rolled back.

## Follow the transaction

```mermaid
sequenceDiagram
    participant Client
    participant Enrollments
    participant Learners as Learners.Contracts
    participant Courses as Courses.Contracts
    participant Session as DatabaseSession
    participant PostgreSQL

    Client->>Enrollments: POST /api/enrollments
    Enrollments->>Session: Begin ReadCommitted
    Enrollments->>Learners: ExistsAsync(learnerId)
    Enrollments->>Courses: ReserveAsync(courseId)
    Courses->>PostgreSQL: atomic UPDATE available_seats
    Enrollments->>PostgreSQL: INSERT enrollment
    Enrollments->>Session: Commit
    Enrollments-->>Client: 201 + Location
```

The three adapters enlist their own context in the same PostgreSQL transaction. If the enrollment insert detects the named duplicate constraint, the exception crosses the transaction runner and the seat reservation is rolled back.

Aspire enriches all three manually registered contexts with PostgreSQL health checks, Npgsql tracing, metrics, and logging. Implicit retries are disabled because the multi-context transaction has an explicit boundary. If retries are desired, they must wrap the complete transaction.

## Verify the boundaries

- `Academy.Enrollments.Application` references only its Domain, Contracts, and the two external Contracts projects.
- `Academy.Database` contains the shared connection/session mechanics only.
- Each schema has its own migration history and no foreign keys to another schema.
- The integration tests cover missing references, full courses, duplicate rollback, exact POST/GET equality, and concurrent last-seat competition.

Run the concurrency proof directly with:

```bash
dotnet test tests/Academy.IntegrationTests \
  --filter-method "Academy.IntegrationTests.EnrollmentsApiTests.Two_learners_competing_for_the_last_seat_produce_one_success_and_one_conflict"
```
