# 0013 — Make notification delivery idempotent

- Status: Accepted for Lab 04
- Date: 2026-08-04

## Context

Delivery is at least once. The process can insert a Notification and stop before marking the outbox row processed, causing the same message to be delivered again.

## Decision

Notifications owns the named unique index `ux_notifications_source_message_id`. A duplicate `source_message_id` is translated to `NotificationDeliveryOutcome.AlreadyDelivered`; the dispatcher marks both `Delivered` and `AlreadyDelivered` as processed.

## Consequences

- Reprocessing a message leaves exactly one internal notification row.
- This is not a universal exactly-once guarantee. A future SMTP or other external transport must define and enforce its own idempotency boundary.
- Replay, retention, poison-message handling, and multi-instance claiming remain explicit future work.
