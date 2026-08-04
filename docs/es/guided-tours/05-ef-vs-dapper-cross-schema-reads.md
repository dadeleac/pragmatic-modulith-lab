# Recorrido de Lab 05 — lecturas cross-schema con EF Core y Dapper

Lab 05 añade `GET /api/enrollments?page=1&pageSize=20`, una proyección informativa propiedad de Enrollments sobre los esquemas `enrollments`, `learners` y `courses`. La baseline usa EF en `lab/05-cross-schema-reads`; el mismo contrato y las mismas pruebas de integración de comportamiento usan Dapper en `experiment/05-dapper-cross-schema-reads`. Lab 04 queda congelado en el tag `v0.4.0`.

## La frontera

Las lecturas puramente informativas pueden consultar varios esquemas dentro del adaptador Infrastructure del caso de uso propietario. Si una lectura condiciona una escritura o protege una invariante, debe utilizar el contrato del módulo propietario y, cuando sea posible, encapsular lectura y modificación en una única capacidad atómica. Por eso `ILearnerDirectory` e `ICourseSeatReservations` no cambian.

`EnrollmentDetailsDto` es un read model plano propio de la consulta. Notifications no participa porque su estado es eventual y no es información canónica de Enrollment.

## Ejecutar la baseline EF

Arranca Aspire, abre Scalar, crea Course, Learner y Enrollment y ejecuta:

```http
GET /api/enrollments?page=1&pageSize=20
```

Inspecciona el trace de la API. EF emite naturalmente dos comandos: `LongCountAsync` y después la proyección ordenada y paginada. El contexto interno, sin tracking, duplica solo las columnas necesarias, usa `ExcludeFromMigrations` y bloquea `SaveChanges`. No posee migraciones. En Read Committed el total y los items pueden observar momentos distintos.

El contexto propietario añade `ix_enrollments_enrolled_at_utc_id` para paginar por `EnrolledAtUtc DESC, Id DESC`. Los comandos de migración de Enrollments deben indicar `--context Academy.Enrollments.Infrastructure.Persistence.EnrollmentsDbContext`; nunca se ejecuta drift ni migraciones sobre el contexto de lectura.

## Comparar Dapper

Cambia a `experiment/05-dapper-cross-schema-reads`, repite el recorrido y observa una única sentencia. Solo cambia este reader informativo: EF continúa en todas las escrituras. Dapper usa el `NpgsqlDataSource` existente y una consulta parametrizada con tabla derivada para el total y lateral join para conservar `TotalCount` incluso con una página vacía.

| Aspecto | EF read DbContext | Dapper |
|---|---|---|
| Expresión | LINQ | SQL |
| Mapping físico duplicado | Sí | No |
| SQL manual | No | Sí |
| Mapping de filas | EF | Dapper |
| Comandos naturales | 2 | 1 sentencia |
| Consistencia total/items | Dos snapshots posibles | Un snapshot |
| Dependencia adicional | No | Dapper |
| Riesgo principal | Contexto global / drift | SQL físico / drift |

El dataset pequeño no permite declarar un ganador absoluto. Compara SQL, duración del trace, mapping y mantenimiento. Las vistas PostgreSQL quedan aplazadas hasta que aparezca presión real por SQL repetido, contrato de base de datos o despliegue.
