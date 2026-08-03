# Pragmatic Modulith Lab

Laboratorio ejecutable en .NET 10 para explorar las decisiones y costes de un monolito modular con Aspire, PostgreSQL, EF Core, CQRS, vertical slices y Clean Architecture pragmática.

[Read in English](README.md)

> Este repositorio es un entorno de aprendizaje, no una plantilla de producción. Su objetivo es que las decisiones arquitectónicas se puedan navegar, ejecutar, medir y discutir.

## Lab 01: walking skeleton

La primera fase implementa una slice completa en el dominio ficticio **Academy**:

- crear un curso;
- consultar un curso por identificador;
- listar cursos con paginación limitada;
- normalizar y proteger la unicidad de los códigos;
- devolver Problem Details consistentes;
- observar API, traces, health checks, migraciones, PostgreSQL y pgWeb desde Aspire.

Los Controllers invocan directamente clases de caso de uso concretas. Lab 01 no añade un dispatcher genérico, repositorio genérico ni Unit of Work propio; las alternativas se podrán comparar cuando exista un problema medible.

## Puesta en marcha

Requisitos:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0);
- un runtime compatible con Docker en ejecución.

```bash
dotnet tool restore
dotnet user-secrets --project src/Academy.AppHost set Parameters:postgres-password "elige-un-secreto-local"
dotnet run --project src/Academy.AppHost
```

La contraseña de PostgreSQL es un parámetro secreto de Aspire y no se guarda en `appsettings.json`,
el código ni el repositorio. Los tests de integración proporcionan un valor efímero. El dashboard
local de Aspire permite acceso anónimo y no solicita el token del navegador. La API utiliza siempre
`http://localhost:5065`; una segunda instancia falla si el puerto ya está ocupado.

Abre la URL del dashboard de Aspire mostrada en la terminal. Desde el recurso `api`, abre su endpoint: la raíz redirige a Scalar.

No existe seed. Crea los datos desde `POST /api/courses`:

```json
{
  "code": "net-101",
  "title": "Arquitectura pragmática"
}
```

La respuesta será `201 Created`, el código devuelto será `NET-101` y `Location` apuntará al recurso creado. PostgreSQL no utiliza un volumen persistente.

## Diseño

Cada módulo aplica **Clean Architecture pragmática**, organizada por casos de uso y vertical slices. Los puertos y adaptadores solo aparecen ante fronteras externas reales.

```text
Presentation ──► Application ──► Domain
                       ▲
                       │
                Infrastructure
```

Application contiene `CreateCourseUseCase`, `GetCourseByIdUseCase` y `ListCoursesUseCase`. Las interfaces se reservan para la persistencia que implementa Infrastructure con EF Core. Los tests de arquitectura impiden dependencias indebidas entre namespaces y reservan `Academy.Courses.Contracts` como superficie intermodular.

El módulo posee `CoursesDbContext`, el esquema `courses`, su migración y su historial. Aspire ejecuta las migraciones como recurso separado antes de arrancar la API.

En la ejecución normal, Aspire proporciona la conexión al recurso de migraciones. Si ejecutas
`dotnet ef` directamente, define `ACADEMY_DESIGNTIME_CONNECTION` en tu shell con una cadena de
conexión local; la factoría de diseño no incluye una contraseña por defecto.

El caso de uso de listado ejecuta deliberadamente dos consultas sin tracking: una para el total y
otra para la proyección. Si hay escrituras concurrentes, pueden observar momentos distintos; un
laboratorio posterior podrá comparar este comportamiento con un read model o una frontera de mayor
consistencia.

Con un solo contexto no se adopta todavía una conclusión sobre DbContext único, migraciones descentralizadas o contexto de migraciones centralizado. Esas alternativas se implementarán cuando exista un segundo contexto y puedan medirse de verdad.

## Verificación

```bash
dotnet tool restore
dotnet restore Academy.slnx
dotnet build Academy.slnx -c Release --no-restore
dotnet test Academy.slnx -c Release --no-build
```

`/health` y `/alive` solo se exponen en el entorno Development en este laboratorio.

Consulta el [recorrido guiado en español](docs/es/guided-tours/01-walking-skeleton.md) o los [ADRs](docs/adr/) para entender las decisiones y consecuencias.

## Licencia

[MIT](LICENSE)
