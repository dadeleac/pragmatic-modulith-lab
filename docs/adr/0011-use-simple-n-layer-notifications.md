# 0011 — Use a simple n-layer architecture for Notifications

- Status: Accepted for Lab 04
- Date: 2026-08-04

## Context

Notifications is an auxiliary module that persists one internal notification and exposes one query. Giving it the same Domain, Application, Infrastructure, and Presentation project split as Enrollments would manufacture boundaries that its behavior does not need.

## Decision

Keep `Academy.Notifications.Contracts` as the real inter-module surface and put `Presentation`, concrete `Services`, and concrete EF `Data` in one `Academy.Notifications` project. Dependencies point from Presentation to Services to Data. `NotificationService` implements `IEnrollmentNotifications`; no internal repository interface exists solely for mocking.

## Consequences

- The module has fewer projects, registrations, and abstractions.
- Its concrete controller, service, and EF repository are easy to navigate.
- Service tests that need to replace persistence are less isolated and therefore use real PostgreSQL integration coverage.
- Layer rules remain explicit, but the Clean Architecture rules of the other modules are not copied here.
