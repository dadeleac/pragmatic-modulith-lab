# Pragmatic Modulith Lab

Laboratorio ejecutable en .NET 10 para explorar las decisiones y costes de un monolito modular con Aspire, PostgreSQL, EF Core, CQRS, vertical slices y Clean Architecture pragmática.

[Read in English](README.md)

> Este repositorio es un entorno de aprendizaje, no una plantilla de producción. Su objetivo es que las decisiones arquitectónicas se puedan navegar, ejecutar, medir y discutir.

> **Rama experimental:** este checkout usa Dapper únicamente para el listado informativo de matrículas. EF Core sigue siendo propietario de todas las escrituras. La baseline seleccionada continúa en `lab/05-cross-schema-reads`; esta rama se conserva para comparar y no está destinada a mergearse en `main`.

## Estado actual: Lab 05 — lecturas cross-schema con EF y Dapper

La aplicación ficticia **Academy** contiene cuatro módulos autónomos:

- **Courses**, introducido en `v0.1.0`, es propietario de los cursos y reserva plazas atómicamente;
- **Learners**, introducido en `v0.2.0`, es propietario del registro y la existencia de alumnos;
- **Enrollments**, introducido en `v0.3.0`, matricula un alumno existente en un curso existente;
- **Notifications**, introducido en `v0.4.0`, registra eventualmente una notificación interna.

`EnrollLearner` reserva una plaza, inserta Enrollment y crea un mensaje outbox tipado de forma atómica. `201 Created` depende solo de esa transacción de negocio. Un dispatcher en segundo plano llama después a Notifications mediante Contracts; un fallo de entrega nunca revierte una matrícula confirmada.

`GET /api/enrollments` devuelve ahora una proyección paginada y determinista enriquecida desde Learners y Courses. La baseline utiliza un contexto EF Core interno de solo lectura; `experiment/05-dapper-cross-schema-reads` conserva el comportamiento con una sentencia Dapper.

Courses, Learners y Enrollments utilizan Clean Architecture pragmática; Notifications compara deliberadamente una estructura n-capas menor. No hay mediator, broker, event bus genérico, framework de outbox, repositorio genérico, Unit of Work propio ni `Common`/`BuildingBlocks` de producción.

## Puesta en marcha

Requisitos:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0);
- un runtime compatible con Docker en ejecución.

```bash
dotnet tool restore
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "elige-un-secreto-local"
dotnet run --project src/Academy.AppHost
```

El dispatcher consulta cada cinco segundos por defecto. Puedes cambiar esa opción de Aspire cuando necesites otra cadencia local:

```bash
dotnet run --project src/Academy.AppHost -- \
  --NotificationDispatcherPollingInterval=00:00:02
```

La contraseña de PostgreSQL es un parámetro secreto de Aspire y no se guarda en `appsettings.json`, el código ni el repositorio. Los tests de integración proporcionan un valor efímero. El dashboard local de Aspire permite acceso anónimo y no solicita el token del navegador. La API utiliza siempre `http://localhost:5065`; una segunda instancia falla si el puerto ya está ocupado.

Abre la URL del dashboard de Aspire mostrada en la terminal. Encontrarás PostgreSQL, pgWeb, `courses-migrations`, `learners-migrations`, `enrollments-migrations`, `notifications-migrations` y la API. Cada migrador espera PostgreSQL y la API espera a los cuatro antes de arrancar.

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

Utiliza esos identificadores para ejecutar la operación de negocio:

```http
POST /api/enrollments
Content-Type: application/json

{
  "learnerId": "<learner-id>",
  "courseId": "<course-id>"
}
```

Devuelve `201 Created`, el DTO y `Location` sin esperar a Notifications. Consulta `GET /api/notifications/enrollments/<enrollment-id>` hasta que cambie de `404` a `200`. El [recorrido de Lab 04](docs/es/guided-tours/04-notifications-outbox.md) incluye el flujo completo, la inspección del almacenamiento, la prueba de idempotencia y la comparación con `experiment/04-direct-post-commit`.

Consulta las matrículas enriquecidas con `GET /api/enrollments?page=1&pageSize=20`. El [recorrido de Lab 05](docs/es/guided-tours/05-ef-vs-dapper-cross-schema-reads.md) muestra en los traces las dos consultas EF y la sentencia única del experimento Dapper.

## Diseño

La API compone cuatro módulos independientes. Cada uno posee Contracts, esquema PostgreSQL e historial de migraciones. Enrollments consume únicamente Courses.Contracts, Learners.Contracts y Notifications.Contracts.

```mermaid
flowchart LR
    Api["Academy.Api<br/>composition root"] --> Courses["Academy.Courses"]
    Api --> Learners["Academy.Learners"]
    Api --> Enrollments["Academy.Enrollments"]
    Api --> Notifications["Academy.Notifications"]
    Enrollments --> Database["Academy.Database<br/>sesión compartida"]
    Courses --> Database
    Learners --> Database
    Courses --> CoursesContracts["Courses.Contracts"]
    Learners --> LearnersContracts["Learners.Contracts"]
    Enrollments --> CoursesContracts
    Enrollments --> LearnersContracts
    Enrollments --> NotificationsContracts["Notifications.Contracts"]
    Notifications --> NotificationsContracts
    Courses --> CoursesSchema["esquema courses"]
    Learners --> LearnersSchema["esquema learners"]
    Enrollments --> EnrollmentsSchema["esquema enrollments"]
    Enrollments -. "proyección informativa" .-> CoursesSchema
    Enrollments -. "proyección informativa" .-> LearnersSchema
    Notifications --> NotificationsSchema["esquema notifications"]
```

Courses, Learners y Enrollments aplican **Clean Architecture pragmática**, organizada por casos de uso y vertical slices:

```text
Presentation ──► Application ──► Domain
                       ▲
                       │
                Infrastructure
```

Contracts es la única superficie prevista para futuros consumidores intermodulares. Los puertos de persistencia permanecen en Application porque son dependencias requeridas por los casos de uso, no contratos públicos del módulo.

Notifications utiliza en cambio un único proyecto de implementación con n-capas concretas:

```text
Presentation ──► Services ──► Data
                       │
                       └──► Contracts
```

No tiene una separación Domain/Application artificial ni un puerto de repositorio para mocking. `NotificationService` implementa `IEnrollmentNotifications` porque existe un consumidor intermodular real.

### Propiedad de datos

| Módulo | Contexto | Esquema | Historial | Invariante único |
|---|---|---|---|---|
| Courses | `CoursesDbContext` | `courses` | `courses.__ef_migrations_history` | `ux_courses_code` |
| Learners | `LearnersDbContext` | `learners` | `learners.__ef_migrations_history` | `ux_learners_email` |
| Enrollments | `EnrollmentsDbContext` | `enrollments` | `enrollments.__ef_migrations_history` | `ux_enrollments_learner_id_course_id`; índice de lectura `ix_enrollments_enrolled_at_utc_id` |
| Notifications | `NotificationsDbContext` | `notifications` | `notifications.__ef_migrations_history` | `ux_notifications_source_message_id`, `ux_notifications_enrollment_id` |

Cada módulo tiene su propio recurso de migración EF de Aspire y aplica únicamente sus migraciones. La API no migra ni llama a `EnsureCreated`.

### Transacción de negocio frente al efecto posterior

```mermaid
flowchart LR
    Directa["Llamada directa post-commit"] --> Ambigua["500 tras commit<br/>o pérdida silenciosa"]
    Peticion["POST Enrollment"] --> Acid["plaza + Enrollment + outbox tipado<br/>una transacción ACID"]
    Acid --> Created["201 Created"]
    Acid --> Dispatcher["dispatcher en background"]
    Dispatcher --> Idempotente["Notification idempotente"]
```

| Alternativa | Respuesta HTTP | Riesgo | Coste |
|---|---|---|---|
| Llamada directa | Puede devolver 500 tras commit | Reintento ambiguo | Bajo |
| Capturar y continuar | 201 | Pérdida silenciosa | Muy bajo |
| Incluir Notifications en la transacción | ACID | Acoplamiento; no cubre efectos externos | Medio |
| Outbox tipado | 201 + eventual | Retraso y duplicados controlados | Alto |

El outbox tipado es el compromiso elegido para Lab 04, no una recomendación universal. Añade tabla, dispatcher, estado de retries, idempotencia, observabilidad, pruebas de consistencia eventual y polling recurrente sobre la base de datos. El intervalo normal es configurable y vale cinco segundos por defecto; solo integración usa 50 milisegundos. Los intentos son ilimitados y únicamente el retraso progresivo queda acotado a cinco minutos. Se omiten deliberadamente dead letters, replay manual, retención, paralelismo y coordinación optimizada multiinstancia.

`Academy.Database` contiene únicamente la conexión Npgsql scoped y `DatabaseSession`. No contiene abstracciones de dominio, repositorios ni modelos de módulos. No hay foreign keys entre esquemas: la existencia se comprueba mediante el módulo propietario, preservando migraciones independientes a cambio de renunciar a integridad referencial física entre módulos.

Los contextos registrados manualmente conservan los health checks de Aspire, el tracing de Npgsql, las métricas y el logging mediante enriquecimiento explícito. Los retries implícitos están deshabilitados porque la transacción multi-contexto tiene una frontera explícita. Si se desean retries, deben envolver la transacción completa.

Para ejecutar `dotnet ef` directamente, define `ACADEMY_DESIGNTIME_CONNECTION` con una conexión local a PostgreSQL. Las factorías de diseño no incluyen una contraseña por defecto.

Learners trata el email como identidad natural del sistema: acepta una única dirección sintácticamente válida, la recorta, la normaliza a minúsculas y limita su longitud a 254 caracteres. El índice único nombrado de PostgreSQL protege la concurrencia. Esta es una regla práctica del laboratorio, no un validador universal de RFC ni de entregabilidad.

Las lecturas puramente informativas pueden consultar varios esquemas dentro del adaptador Infrastructure propietario. Si una lectura condiciona una escritura o protege una invariante, debe usar el contrato público propietario y preferiblemente una capacidad atómica. El reader EF ejecuta dos sentencias sin tracking y total e items pueden observar momentos distintos. `ExcludeFromMigrations` evita ownership, no drift; el contexto específico no debe convertirse en global. Las vistas PostgreSQL quedan aplazadas hasta que exista presión por SQL repetido, contrato de base de datos o despliegue.

## Verificación

```bash
dotnet tool restore
dotnet restore Academy.slnx
dotnet format Academy.slnx --verify-no-changes --no-restore
dotnet build Academy.slnx -c Release --no-restore
dotnet test Academy.slnx -c Release --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Courses/Academy.Courses/Academy.Courses.csproj \
  --context Academy.Courses.Infrastructure.Persistence.CoursesDbContext \
  --configuration Release --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Learners/Academy.Learners/Academy.Learners.csproj \
  --context Academy.Learners.Infrastructure.Persistence.LearnersDbContext \
  --configuration Release --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Enrollments/Academy.Enrollments.Infrastructure/Academy.Enrollments.Infrastructure.csproj \
  --context Academy.Enrollments.Infrastructure.Persistence.EnrollmentsDbContext \
  --configuration Release --no-build
dotnet ef migrations has-pending-model-changes \
  --project src/Modules/Notifications/Academy.Notifications/Academy.Notifications.csproj \
  --context Academy.Notifications.Data.NotificationsDbContext \
  --configuration Release \
  --no-build
```

`/health` y `/alive` solo se exponen en el entorno Development en este laboratorio. Los tests también verifican la reserva atómica, el rollback del duplicado, la competencia por la última plaza y la igualdad exacta entre los DTO de POST y GET.

- [Recorrido de Lab 01](docs/es/guided-tours/01-walking-skeleton.md) — tag `v0.1.0`
- [Recorrido de Lab 02](docs/es/guided-tours/02-learners-second-module.md) — tag `v0.2.0`
- [Recorrido de Lab 03](docs/es/guided-tours/03-enrollments-acid.md) — tag `v0.3.0`
- [Recorrido de Lab 04](docs/es/guided-tours/04-notifications-outbox.md) — tag `v0.4.0`
- [Recorrido de Lab 05](docs/es/guided-tours/05-ef-vs-dapper-cross-schema-reads.md) — tag `v0.5.0`
- [Guided tours in English](docs/guided-tours/)
- [Architecture decision records](docs/adr/)

## Roadmap

| Release | Experimento |
|---|---|
| `v0.1.0` | Esqueleto ejecutable de Courses |
| `v0.2.0` | Learners como segundo módulo autónomo |
| `v0.3.0` | Enrollments, capas físicas y escrituras intermodulares |
| `v0.4.0` | Notifications y efectos post-commit |
| `v0.5.0` | Read models cross-schema y alternativas EF/Dapper |

## Licencia

[MIT](LICENSE)
