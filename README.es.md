# Pragmatic Modulith Lab

Laboratorio ejecutable en .NET 10 para explorar las decisiones y costes de un monolito modular con Aspire, PostgreSQL, EF Core, CQRS, vertical slices y Clean Architecture pragmática.

[Read in English](README.md)

> Este repositorio es un entorno de aprendizaje, no una plantilla de producción. Su objetivo es que las decisiones arquitectónicas se puedan navegar, ejecutar, medir y discutir.

## Estado actual: Lab 03 — ACID entre fronteras de módulos

La aplicación ficticia **Academy** contiene tres módulos de negocio autónomos:

- **Courses**, introducido en `v0.1.0`, es propietario de los cursos y reserva plazas atómicamente;
- **Learners**, introducido en `v0.2.0`, es propietario del registro y la existencia de alumnos;
- **Enrollments**, introducido en `v0.3.0`, matricula un alumno existente en un curso existente.

`EnrollLearner` coordina tres `DbContext` independientes mediante una única conexión y transacción PostgreSQL scoped. Cada módulo escribe solo sus datos y la comunicación entre módulos utiliza Contracts. Una reserva o inserción fallida revierte la transacción completa.

Los Controllers invocan directamente clases de caso de uso concretas. No hay dispatcher genérico, repositorio genérico, Unit of Work propio ni proyecto `Common`/`BuildingBlocks` de producción. Solo se comparten las reglas estructurales dentro de los tests de arquitectura.

## Puesta en marcha

Requisitos:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0);
- un runtime compatible con Docker en ejecución.

```bash
dotnet tool restore
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "elige-un-secreto-local"
dotnet run --project src/Academy.AppHost
```

La contraseña de PostgreSQL es un parámetro secreto de Aspire y no se guarda en `appsettings.json`, el código ni el repositorio. Los tests de integración proporcionan un valor efímero. El dashboard local de Aspire permite acceso anónimo y no solicita el token del navegador. La API utiliza siempre `http://localhost:5065`; una segunda instancia falla si el puerto ya está ocupado.

Abre la URL del dashboard de Aspire mostrada en la terminal. Encontrarás PostgreSQL, pgWeb, `courses-migrations`, `learners-migrations`, `enrollments-migrations` y la API. Cada recurso de migración espera PostgreSQL y la API espera a los tres antes de arrancar. La raíz del endpoint `api` redirige a Scalar.

No existe seed y PostgreSQL no utiliza un volumen persistente. Crea los datos desde Scalar:

```http
POST /api/courses
Content-Type: application/json

{
  "code": "net-101",
  "title": "Arquitectura pragmática",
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

Ambas operaciones devuelven `201 Created`, un identificador UUID v7 y `Location`. El código del curso se normaliza a mayúsculas y el email a minúsculas.

Utiliza esos identificadores para ejecutar la operación protagonista de Lab 03:

```http
POST /api/enrollments
Content-Type: application/json

{
  "learnerId": "<learner-id>",
  "courseId": "<course-id>"
}
```

Devuelve `201 Created`, el DTO de Enrollment y `/api/enrollments/<enrollment-id>` en `Location`. El [recorrido de Lab 03](docs/es/guided-tours/03-enrollments-acid.md) sigue ese recurso, demuestra el rollback de un duplicado y comprueba las plazas restantes.

## Diseño

La API compone tres módulos independientes. Cada uno posee Contracts, esquema PostgreSQL e historial de migraciones. Enrollments solo consume Courses.Contracts y Learners.Contracts.

```mermaid
flowchart LR
    Api["Academy.Api<br/>composition root"] --> Courses["Academy.Courses"]
    Api --> Learners["Academy.Learners"]
    Api --> Enrollments["Academy.Enrollments"]
    Enrollments --> Database["Academy.Database<br/>sesión compartida"]
    Courses --> Database
    Learners --> Database
    Courses --> CoursesContracts["Courses.Contracts"]
    Learners --> LearnersContracts["Learners.Contracts"]
    Enrollments --> CoursesContracts
    Enrollments --> LearnersContracts
    Courses --> CoursesSchema["esquema courses"]
    Learners --> LearnersSchema["esquema learners"]
    Enrollments --> EnrollmentsSchema["esquema enrollments"]
```

Dentro de cada módulo se aplica **Clean Architecture pragmática**, organizada por casos de uso y vertical slices:

```text
Presentation ──► Application ──► Domain
                       ▲
                       │
                Infrastructure
```

Contracts es la única superficie prevista para futuros consumidores intermodulares. Los puertos de persistencia permanecen en Application porque son dependencias requeridas por los casos de uso, no contratos públicos del módulo.

### Propiedad de datos

| Módulo | Contexto | Esquema | Historial | Invariante único |
|---|---|---|---|---|
| Courses | `CoursesDbContext` | `courses` | `courses.__ef_migrations_history` | `ux_courses_code` |
| Learners | `LearnersDbContext` | `learners` | `learners.__ef_migrations_history` | `ux_learners_email` |
| Enrollments | `EnrollmentsDbContext` | `enrollments` | `enrollments.__ef_migrations_history` | `ux_enrollments_learner_id_course_id` |

Cada módulo tiene su propio recurso de migración EF de Aspire y aplica únicamente sus migraciones. La API no migra ni llama a `EnsureCreated`.

`Academy.Database` contiene únicamente la conexión Npgsql scoped y `DatabaseSession`. No contiene abstracciones de dominio, repositorios ni modelos de módulos. No hay foreign keys entre esquemas: la existencia se comprueba mediante el módulo propietario, preservando migraciones independientes a cambio de renunciar a integridad referencial física entre módulos.

Los contextos registrados manualmente conservan los health checks de Aspire, el tracing de Npgsql, las métricas y el logging mediante enriquecimiento explícito. Los retries implícitos están deshabilitados porque la transacción multi-contexto tiene una frontera explícita. Si se desean retries, deben envolver la transacción completa.

Para ejecutar `dotnet ef` directamente, define `ACADEMY_DESIGNTIME_CONNECTION` con una conexión local a PostgreSQL. Las factorías de diseño no incluyen una contraseña por defecto.

Learners trata el email como identidad natural del sistema: acepta una única dirección sintácticamente válida, la recorta, la normaliza a minúsculas y limita su longitud a 254 caracteres. El índice único nombrado de PostgreSQL protege la concurrencia. Esta es una regla práctica del laboratorio, no un validador universal de RFC ni de entregabilidad.

Los listados ejecutan deliberadamente dos consultas sin tracking: una para el total y otra para la proyección. Con escrituras concurrentes pueden observar momentos distintos; esa es la semántica actual de estas consultas.

## Verificación

```bash
dotnet tool restore
dotnet restore Academy.slnx
dotnet format Academy.slnx --verify-no-changes --no-restore
dotnet build Academy.slnx -c Release --no-restore
dotnet test Academy.slnx -c Release --no-build
```

`/health` y `/alive` solo se exponen en el entorno Development en este laboratorio. Los tests también verifican la reserva atómica, el rollback del duplicado, la competencia por la última plaza y la igualdad exacta entre los DTO de POST y GET.

- [Recorrido de Lab 01](docs/es/guided-tours/01-walking-skeleton.md) — tag `v0.1.0`
- [Recorrido de Lab 02](docs/es/guided-tours/02-learners-second-module.md) — tag `v0.2.0`
- [Recorrido de Lab 03](docs/es/guided-tours/03-enrollments-acid.md)
- [Guided tours in English](docs/guided-tours/)
- [Architecture decision records](docs/adr/)

## Licencia

[MIT](LICENSE)
