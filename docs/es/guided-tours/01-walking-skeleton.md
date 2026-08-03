# Recorrido del Lab 01 — walking skeleton

Este recorrido dura unos 15 minutos. Empieza por el comportamiento ejecutable y después sigue una petición por el código.

Describe el baseline exacto de `v0.1.0`. En una etiqueta posterior pueden aparecer recursos de módulos adicionales; haz checkout de `v0.1.0` para reproducir el grafo original sin cambios.

## 1. Arrancar la topología

Con un runtime compatible con Docker en ejecución:

```bash
dotnet tool restore
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "elige-un-secreto-local"
dotnet run --project src/Academy.AppHost
```

La contraseña de PostgreSQL permanece en user secrets. El dashboard local de Aspire permite acceso
anónimo y la API está siempre disponible en `http://localhost:5065`. En este laboratorio, `/health`
y `/alive` solo se exponen en el entorno Development.

Abre la URL del dashboard de Aspire mostrada en la terminal. Deberías encontrar:

- `postgres` y su base lógica `academy`;
- `pgweb`;
- `courses-migrations`;
- `api`.

La API espera a que termine `courses-migrations`, y las migraciones esperan a la base de datos. El orden forma parte del modelo observable.

## 2. Crear el primer dato desde Scalar

Abre el endpoint de la API desde Aspire. La raíz redirige a `/scalar`.

Ejecuta `POST /api/courses`:

```json
{
  "code": "net-101",
  "title": "Arquitectura pragmática"
}
```

Comprueba que:

- el estado es `201 Created`;
- el código devuelto es `NET-101`;
- el identificador es UUID v7;
- `createdAtUtc` está en UTC;
- `Location` apunta a `GET /api/courses/{id}`.

Consulta esa URL y después ejecuta `GET /api/courses?page=1&pageSize=20`.

## 3. Provocar errores controlados

Vuelve a enviar el mismo código con otro casing. El índice único nombrado de PostgreSQL protege la concurrencia, Infrastructure traduce únicamente ese índice y la API devuelve Problem Details con `409`.

Prueba un código de dos caracteres y un identificador aleatorio. Compara los cuerpos `400` y `404`: contienen un tipo de problema estable y el identificador del trace.

## 4. Observar en Aspire

- Revisa los logs estructurados de la API.
- Localiza duración y trace identifier.
- Abre el trace distribuido.
- Navega por `courses.courses` y `courses.__ef_migrations_history` con pgWeb.

Los cuerpos HTTP no se registran deliberadamente.

## 5. Seguir la escritura por el código

```mermaid
sequenceDiagram
    participant Cliente
    participant Controller as CoursesController
    participant Caso as CreateCourseUseCase
    participant Dominio as Course
    participant Puerto as ICreateCoursePersistence
    participant Adaptador as EfCoursesPersistence
    participant BBDD as PostgreSQL

    Cliente->>Controller: POST /api/courses
    Controller->>Caso: ExecuteAsync(command)
    Caso->>Dominio: Create(id, code, title, time)
    Caso->>Puerto: CreateAsync(course)
    Puerto->>Adaptador: adaptador EF
    Adaptador->>BBDD: INSERT + SaveChanges
    BBDD-->>Adaptador: fila confirmada
    Adaptador-->>Caso: creado
    Caso-->>Controller: CourseDto
    Controller-->>Cliente: 201 + Location
```

1. `CoursesController` transforma la entrada HTTP en `CreateCourseCommand`.
2. Invoca directamente `CreateCourseUseCase.ExecuteAsync`.
3. El caso de uso obtiene el tiempo, crea un UUID v7 y delega las invariantes en `Course.Create`.
4. Application utiliza `ICreateCoursePersistence`, un puerto de salida real.
5. `EfCoursesPersistence` añade la entidad y ejecuta un único `SaveChangesAsync`.
6. Una colisión del índice se convierte en conflicto de aplicación sin filtrar `PostgresException`.

No existe un dispatcher oculto. En un laboratorio posterior se podrán comparar esta llamada directa y otras opciones de dispatching.

## 6. Romper una frontera de forma segura

Añade temporalmente una dependencia de EF en un namespace de Application o referencia Presentation desde Domain. Ejecuta:

```bash
dotnet test tests/Academy.ArchitectureTests
```

La regla correspondiente debe fallar. Deshaz el experimento después.

## 7. Preguntas para debatir

- ¿Siguen siendo cómodos los casos de uso concretos cuando aparecen varias preocupaciones transversales?
- ¿Qué pertenece al middleware HTTP y qué debe envolver el comportamiento de Application?
- ¿El puerto representa una frontera tecnológica o solo facilita un mock?
- ¿Qué fallos nuevos aparecen cuando un caso de uso participa en dos DbContexts?
- ¿Qué alternativa de migraciones solo puede evaluarse cuando exista ese segundo contexto?
