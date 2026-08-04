# 0010 — Normalize persisted timestamps to PostgreSQL microseconds

- Status: Accepted for Lab 03
- Date: 2026-08-04

## Context

.NET timestamps can represent 100-nanosecond ticks, while PostgreSQL `timestamp with time zone` stores microsecond precision. A value containing sub-microsecond ticks can therefore change during a write/read round trip. Lab 03 exposed this mismatch when an Enrollment created with `AddTicks(7)` was persisted and the DTO returned by POST no longer compared exactly with the DTO returned by GET.

The issue is not specific to Enrollments. Any module that persists a .NET timestamp and later relies on exact value equality can encounter the same truncation.

## Decision

Course, Learner, and Enrollment normalize UTC timestamps to microsecond precision before storing them in domain state. Inputs are converted to UTC and their residual ticks below one microsecond are removed. DTOs therefore expose the same value before and after PostgreSQL persistence.

Tests retain a regression case with a timestamp offset by seven 100-nanosecond ticks and assert exact POST/GET Enrollment equality.

## Consequences

- Domain values match PostgreSQL's effective precision before persistence.
- Exact DTO equality is stable across the database round trip.
- Sub-microsecond information is deliberately discarded.
- Future persisted timestamp properties must apply the same normalization or explicitly document different equality semantics.
