# Recorrido del Lab 03 — ACID entre fronteras de módulos

Este recorrido sigue el caso de uso implementado `EnrollLearner` y su frontera operativa.

## Arrancar la topología

```bash
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "elige-un-secreto-local"
dotnet run --project src/Academy.AppHost
```

Aspire muestra `postgres`, `pgweb`, `courses-migrations`, `learners-migrations`, `enrollments-migrations` y `api`. Cada recurso de migración espera PostgreSQL y la API espera a los tres antes de estar saludable.

## Crear los datos propietarios

Crea un alumno y un curso con capacidad explícita:

```http
POST /api/courses
Content-Type: application/json

{"code":"NET-101","title":"Arquitectura pragmática","capacity":2}
```

```http
POST /api/learners
Content-Type: application/json

{"email":"ada@example.test","name":"Ada Lovelace"}
```

Los dos módulos son propietarios de sus escrituras. Enrollments no accede a las tablas ni al `DbContext` de otro módulo.

Copia el `id` devuelto por cada petición y ejecuta el caso de uso protagonista de Lab 03:

```http
POST /api/enrollments
Content-Type: application/json

{
  "learnerId": "<learner-id>",
  "courseId": "<course-id>"
}
```

La respuesta es `201 Created`. El cuerpo contiene el nuevo Enrollment y la cabecera `Location` apunta a `/api/enrollments/<enrollment-id>`. Sigue esa ubicación y compara el DTO completo:

```http
GET /api/enrollments/<enrollment-id>
```

Consulta después el curso:

```http
GET /api/courses/<course-id>
```

`availableSeats` vale ahora `1`. Repite el mismo `POST /api/enrollments`: la constraint única nombrada produce `409 Conflict` con tipo `urn:academy:problems:duplicate-enrollment`. Vuelve a consultar el curso; `availableSeats` sigue valiendo `1` porque la reserva de la petición duplicada se ha revertido.

## Seguir la transacción

```mermaid
sequenceDiagram
    participant Cliente
    participant Enrollments
    participant Learners as Learners.Contracts
    participant Courses as Courses.Contracts
    participant Sesion as DatabaseSession
    participant PostgreSQL

    Cliente->>Enrollments: POST /api/enrollments
    Enrollments->>Sesion: Begin ReadCommitted
    Enrollments->>Learners: ExistsAsync(learnerId)
    Enrollments->>Courses: ReserveAsync(courseId)
    Courses->>PostgreSQL: UPDATE atómico de available_seats
    Enrollments->>PostgreSQL: INSERT enrollment
    Enrollments->>Sesion: Commit
    Enrollments-->>Cliente: 201 + Location
```

Los tres adaptadores incorporan su contexto a la misma transacción PostgreSQL. Si la inserción detecta la constraint de duplicado nombrada, la excepción atraviesa el runner y la reserva se revierte.

Aspire enriquece los tres contextos registrados manualmente con health checks de PostgreSQL, tracing de Npgsql, métricas y logging. Los retries implícitos están deshabilitados porque la transacción multi-contexto tiene una frontera explícita. Si se desean retries, deben envolver la transacción completa.

## Verificar las fronteras

- `Academy.Enrollments.Application` solo referencia su Domain, Contracts y los dos proyectos externos de Contracts.
- `Academy.Database` contiene únicamente la mecánica de conexión y sesión compartida.
- Cada esquema conserva su historial de migraciones y no tiene foreign keys hacia otro esquema.
- Los tests de integración cubren referencias inexistentes, cursos llenos, rollback del duplicado, igualdad exacta POST/GET y competencia concurrente por la última plaza.

Ejecuta directamente la prueba de concurrencia con:

```bash
dotnet test tests/Academy.IntegrationTests \
  --filter-method "Academy.IntegrationTests.EnrollmentsApiTests.Two_learners_competing_for_the_last_seat_produce_one_success_and_one_conflict"
```
