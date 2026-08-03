# Recorrido del Lab 02 — un segundo módulo autónomo

Este recorrido dura unos 20 minutos. Parte del baseline de Lab 01 y examina qué se vuelve observable cuando Learners añade un segundo módulo, esquema y `DbContext` sin introducir todavía un caso de uso intermodular.

## 1. Arrancar la topología ampliada

Con un runtime compatible con Docker en ejecución:

```bash
dotnet tool restore
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "elige-un-secreto-local"
dotnet run --project src/Academy.AppHost
```

Abre la URL del dashboard de Aspire mostrada en la terminal. El grafo contiene ahora:

- `postgres` y la base lógica `academy`;
- `pgweb`;
- `courses-migrations`;
- `learners-migrations`;
- `api`.

Los dos recursos de migraciones esperan a PostgreSQL y pueden finalizar de forma independiente. La API espera a ambos. Así se ve la estrategia de migraciones propiedad de cada módulo sin ejecutarlas dentro del proceso web.

## 2. Ejecutar dos recorridos independientes

Abre el endpoint de la API y crea un curso desde Scalar como en Lab 01. Después ejecuta:

```http
POST /api/learners
Content-Type: application/json

{
  "email": "Ada.Lovelace@Example.com",
  "name": "  Ada  Lovelace  "
}
```

Comprueba que:

- el estado es `201 Created`;
- el email es `ada.lovelace@example.com`;
- se eliminan los espacios exteriores del nombre, pero se conserva su espaciado interior;
- el identificador es UUID v7;
- `registeredAtUtc` está en UTC;
- `Location` apunta a `GET /api/learners/{id}`.

Sigue `Location` y ejecuta `GET /api/learners?page=1&pageSize=20`. Ninguna operación consulta Courses.

## 3. Probar la invariante respaldada por la base de datos

Registra el mismo email usando otro casing. Application normaliza ambas entradas y el índice nombrado `ux_learners_email` de PostgreSQL sigue siendo la autoridad segura ante concurrencia. El adaptador traduce únicamente esa constraint a Problem Details con `409`.

Prueba un email mal formado, una forma con nombre visible como `Ada <ada@example.com>` y un identificador aleatorio. Compara validación HTTP, validación de dominio y not found. Todos los Problem Details incluyen el trace identifier.

## 4. Inspeccionar la propiedad de datos

Abre pgWeb y compara:

- `courses.courses` y `courses.__ef_migrations_history`;
- `learners.learners` y `learners.__ef_migrations_history`.

Ambos esquemas viven en la misma base ACID, pero cada contexto de runtime solo modela sus propios datos. Todavía ninguna transacción necesita ambos contextos, por lo que no hay coordinador que inspeccionar.

## 5. Seguir el registro por el código

```mermaid
sequenceDiagram
    participant Cliente
    participant Controller as LearnersController
    participant Caso as RegisterLearnerUseCase
    participant Dominio as Learner
    participant Puerto as IRegisterLearnerPersistence
    participant Adaptador as EfLearnersPersistence
    participant BBDD as PostgreSQL

    Cliente->>Controller: POST /api/learners
    Controller->>Caso: ExecuteAsync(command)
    Caso->>Dominio: Register(id, email, name, time)
    Caso->>Puerto: TryAddAsync(learner)
    Puerto->>Adaptador: adaptador EF
    Adaptador->>BBDD: INSERT + SaveChanges
    BBDD-->>Adaptador: fila o violación única nombrada
    Adaptador-->>Caso: añadido / conflicto
    Caso-->>Controller: LearnerDto
    Controller-->>Cliente: 201 + Location
```

La forma se parece a Courses de manera intencionada. El código de producción permanece explícito en cada módulo; solo las aserciones estructurales repetidas se reutilizan en `Academy.ArchitectureTests`.

## 6. Demostrar la frontera de compilación

Añade temporalmente una referencia de Learners a `Academy.Courses` o utiliza un tipo de su implementación desde un namespace de Learners. Ejecuta:

```bash
dotnet test tests/Academy.ArchitectureTests
```

La regla intermodular debe fallar. Un futuro consumidor podrá referenciar el proyecto Contracts de otro módulo, pero Lab 02 no necesita esa dependencia. Deshaz el experimento después.

## 7. Distinguir lo demostrado de lo pendiente

Lab 02 demuestra que contextos e historiales propiedad de cada módulo pueden operar de forma independiente en un solo despliegue. No demuestra cómo hacer atómico un caso de uso que participe en ambos contextos. Para eso necesitamos Enrollments y un test que provoque un fallo entre dos escrituras.

## 8. Preguntas para debatir

- ¿Qué duplicación de producción aporta evidencia y cuál empieza a generar fricción?
- ¿El helper de tests aclara la regla o la oculta?
- ¿Es el email una identidad natural adecuada para este contexto?
- ¿Qué coste operativo aparece con dos recursos de migraciones? ¿Cómo sería con doce?
- ¿Qué datos siguen faltando antes de elegir una estrategia de Unit of Work multicontexto?
