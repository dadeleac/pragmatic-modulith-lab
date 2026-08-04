# Lab 04 guided tour — Notifications and reliable post-commit effects

This tour starts from the Lab 04 branch. Earlier tours remain historical descriptions of their release tags.

## 1. Start the topology

```bash
dotnet run --project src/Academy.AppHost
```

Aspire starts PostgreSQL, pgWeb, four module-owned migration resources, and then the API. In integration tests pgWeb is disabled.

## 2. Create the business inputs

Create a Course and Learner with `POST /api/courses` and `POST /api/learners`, as in the earlier tours. Keep both returned identifiers.

## 3. Commit the Enrollment

```http
POST /api/enrollments
Content-Type: application/json

{
  "learnerId": "<learner-id>",
  "courseId": "<course-id>"
}
```

`201 Created` means the seat reservation, Enrollment, and typed outbox row committed. It does not mean that Notifications has already processed the message. Immediately follow `Location` to confirm the Enrollment independently.

## 4. Poll for the eventual effect

```http
GET /api/notifications/enrollments/<enrollment-id>
```

An early request may return `404 urn:academy:problems:notification-not-found`. Poll until it returns `200 NotificationDto`; do not interpret the temporary `404` as rollback of the Enrollment.

## 5. Inspect ownership and completion

In pgWeb, inspect:

```sql
select *
from enrollments.enrollment_notification_outbox
where enrollment_id = '<enrollment-id>';

select *
from notifications.notifications
where enrollment_id = '<enrollment-id>';
```

The outbox belongs to Enrollments and has `processed_at_utc`; the final row belongs to Notifications. No module reads or writes the other's table in production code.

## 6. Run the idempotency proof

```bash
dotnet test tests/Academy.IntegrationTests -c Release -- \
  --filter-method Academy.IntegrationTests.NotificationsApiTests.Reprocessing_a_delivered_message_is_idempotent
```

The test makes a processed message pending again. Delivery returns `AlreadyDelivered`, the dispatcher completes the outbox row, and the notification count remains one.

## 7. Compare the direct experiment

```bash
git show experiment/04-direct-post-commit:docs/experiments/04-direct-post-commit.md
```

That branch freezes the executable failure: the transaction commits, delivery throws, the request fails, and a retry becomes ambiguous. The Lab 04 tip contains only the typed-outbox strategy.
