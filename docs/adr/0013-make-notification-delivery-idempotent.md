# 0013 — Make notification delivery idempotent

- Status: Accepted for Lab 04
- Date: 2026-08-04

## Context

Delivery is at least once. The process can insert a Notification and stop before marking the outbox row processed, causing the same message to be delivered again.

## Decision

Notifications owns the named unique indexes `ux_notifications_source_message_id` and `ux_notifications_enrollment_id`. The first makes redelivery of the same message idempotent; the second protects the singular notification-per-Enrollment invariant used by the query endpoint, even if a producer supplies a different message ID. A violation of either index is translated to `NotificationDeliveryOutcome.AlreadyDelivered`; the dispatcher marks both `Delivered` and `AlreadyDelivered` as processed.

## Consequences

- Reprocessing a message, or delivering a second message for the same Enrollment, leaves exactly one internal notification row.
- This is not a universal exactly-once guarantee. A future SMTP or other external transport must define and enforce its own idempotency boundary.
- Replay, retention, poison-message handling, and multi-instance claiming remain explicit future work.
