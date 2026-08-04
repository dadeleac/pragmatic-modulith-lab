# Recorrido de Lab 04 — Notifications y efectos post-commit fiables

Este recorrido parte de la rama de Lab 04. Los recorridos anteriores siguen describiendo históricamente sus tags.

## 1. Arrancar la topología

```bash
dotnet run --project src/Academy.AppHost
```

Aspire inicia PostgreSQL, pgWeb, cuatro migradores propiedad de sus módulos y, después, la API. Los tests de integración deshabilitan pgWeb.

## 2. Crear los datos de negocio

Crea un Course y un Learner con `POST /api/courses` y `POST /api/learners`, como en los recorridos anteriores. Conserva ambos identificadores.

## 3. Confirmar Enrollment

```http
POST /api/enrollments
Content-Type: application/json

{
  "learnerId": "<learner-id>",
  "courseId": "<course-id>"
}
```

`201 Created` significa que la reserva, Enrollment y el mensaje outbox tipado hicieron commit. No significa que Notifications ya lo haya procesado. Sigue `Location` inmediatamente para comprobar Enrollment de forma independiente.

## 4. Esperar el efecto eventual

```http
GET /api/notifications/enrollments/<enrollment-id>
```

Una consulta temprana puede devolver `404 urn:academy:problems:notification-not-found`. Haz polling hasta recibir `200 NotificationDto`; ese `404` temporal no revierte Enrollment.

## 5. Inspeccionar propiedad y finalización

En pgWeb ejecuta:

```sql
select *
from enrollments.enrollment_notification_outbox
where enrollment_id = '<enrollment-id>';

select *
from notifications.notifications
where enrollment_id = '<enrollment-id>';
```

El outbox pertenece a Enrollments y contiene `processed_at_utc`; la fila final pertenece a Notifications. Ningún módulo accede a la tabla del otro desde código de producción.

## 6. Ejecutar la prueba de idempotencia

```bash
dotnet test tests/Academy.IntegrationTests -c Release -- \
  --filter-method Academy.IntegrationTests.NotificationsApiTests.Reprocessing_a_delivered_message_is_idempotent
```

La prueba vuelve a dejar pendiente un mensaje procesado. La entrega devuelve `AlreadyDelivered`, el dispatcher completa el outbox y el número de notificaciones permanece en uno.

## 7. Comparar el experimento directo

```bash
git show experiment/04-direct-post-commit:docs/experiments/04-direct-post-commit.md
```

Esa rama congela el fallo ejecutable: la transacción confirma, la entrega lanza una excepción, la petición falla y el reintento queda ambiguo. La punta de Lab 04 contiene únicamente la estrategia de outbox tipado.
