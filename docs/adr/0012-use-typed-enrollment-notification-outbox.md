# 0012 — Use a typed transactional outbox for enrollment notifications

- Status: Accepted for Lab 04
- Date: 2026-08-04

## Context

A direct call after commit can return `500` after the seat and Enrollment are already durable. Retrying then conflicts, while the notification is still missing. Catching the delivery exception changes the response to `201` but silently loses the effect. Including Notifications in the transaction couples the modules and does not generalize to an external side effect.

## Decision

Enrollments owns `enrollments.enrollment_notification_outbox`. Application explicitly creates one `EnrollmentNotificationMessage`; Infrastructure adds Enrollment and the typed row to one `EnrollmentsDbContext` and performs one `SaveChangesAsync` inside the existing cross-module transaction. A scoped background dispatcher reads small batches sequentially, delivers them, and records success or a progressive retry whose delay is capped.

This is one purpose-built message, port, use case, table, and worker. It is not an event bus, polymorphic event store, broker integration, or reusable outbox framework.

## Consequences

- The HTTP response depends on the durable business transaction, not Notification availability.
- The price is an extra table, dispatcher, retries, idempotency, observability, and eventual-consistency tests.
- A failure increments attempts without reopening or changing Enrollment and course capacity.
- Retry attempts are unlimited; only the progressive delay is capped at five minutes. A poison message therefore produces one error log on every attempt until the underlying problem is corrected.
- Polling also has a database cost when no work exists: each application instance creates a scope and queries the outbox every five seconds by default. The interval is configurable, and integration tests alone reduce it to 50 milliseconds.
- The current worker deliberately has no dead-letter queue, manual replay, retention, parallelism, or optimized multi-replica coordination.
