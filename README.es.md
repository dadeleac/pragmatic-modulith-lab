# Pragmatic Modulith Lab

Laboratorio ejecutable en .NET 10 para explorar las decisiones y costes de un monolito modular con Aspire, PostgreSQL, EF Core, CQRS, vertical slices y Clean Architecture pragmática.

[Read in English](README.md)

> Este repositorio es un entorno de aprendizaje, no una plantilla de producción. Su objetivo es que las decisiones arquitectónicas se puedan navegar, ejecutar, medir y discutir.

## Estado actual: Lab 02

La aplicación ficticia **Academy** contiene dos módulos de negocio autónomos:

- **Courses**, introducido en `v0.1.0`, permite crear, consultar y listar cursos;
- **Learners**, introducido en `v0.2.0`, permite registrar, consultar y listar alumnos.

Lab 02 comprueba que la estructura del primer módulo se puede repetir, que las fronteras de compilación son reales y qué implica operar un segundo `DbContext`. Todavía no existe un caso de uso intermodular ni una transacción que participe en ambos contextos; esa comparación queda reservada para Enrollments.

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

Abre la URL del dashboard de Aspire mostrada en la terminal. Encontrarás PostgreSQL, pgWeb, dos recursos de migraciones y la API. La raíz del endpoint `api` redirige a Scalar.

No existe seed y PostgreSQL no utiliza un volumen persistente. Crea los datos desde Scalar:

```http
POST /api/courses
Content-Type: application/json

{
  "code": "net-101",
  "title": "Arquitectura pragmática"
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

## Diseño

La API compone dos módulos independientes. Cada uno posee un proyecto Contracts y un esquema PostgreSQL, pero ninguno referencia al otro.

```mermaid
flowchart LR
    Api["Academy.Api<br/>composition root"] --> Courses["Academy.Courses"]
    Api --> Learners["Academy.Learners"]
    Courses --> CoursesContracts["Courses.Contracts"]
    Learners --> LearnersContracts["Learners.Contracts"]
    Courses --> CoursesSchema["esquema courses"]
    Learners --> LearnersSchema["esquema learners"]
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

Aspire ejecuta `courses-migrations` y `learners-migrations` como recursos separados. Ambos esperan a PostgreSQL y la API espera a que los dos finalicen. El proceso web no llama a `EnsureCreated` ni a `Database.Migrate()`.

Tener dos contextos independientes permite observar fronteras y operación de migraciones, pero no permite elegir todavía cómo coordinar un commit entre ellos. Las alternativas de contexto único, migraciones descentralizadas o contexto de migraciones centralizado se implementarán cuando Enrollments introduzca una escritura intermodular real.

Para ejecutar `dotnet ef` directamente, define `ACADEMY_DESIGNTIME_CONNECTION` con una conexión local a PostgreSQL. Las factorías de diseño no incluyen una contraseña por defecto.

Learners trata el email como identidad natural del sistema: acepta una única dirección sintácticamente válida, la recorta, la normaliza a minúsculas y limita su longitud a 254 caracteres. El índice único nombrado de PostgreSQL protege la concurrencia. Esta es una regla práctica del laboratorio, no un validador universal de RFC ni de entregabilidad.

Los listados ejecutan deliberadamente dos consultas sin tracking: una para el total y otra para la proyección. Con escrituras concurrentes pueden observar momentos distintos; un laboratorio posterior podrá comparar este comportamiento con un read model o una frontera más fuerte.

## Verificación

```bash
dotnet tool restore
dotnet restore Academy.slnx
dotnet format Academy.slnx --verify-no-changes --no-restore
dotnet build Academy.slnx -c Release --no-restore
dotnet test Academy.slnx -c Release --no-build
```

`/health` y `/alive` solo se exponen en el entorno Development en este laboratorio.

- [Recorrido del Lab 01](docs/es/guided-tours/01-walking-skeleton.md)
- [Recorrido del Lab 02](docs/es/guided-tours/02-learners-second-module.md)
- [Architecture decision records](docs/adr/)

## Licencia

[MIT](LICENSE)
