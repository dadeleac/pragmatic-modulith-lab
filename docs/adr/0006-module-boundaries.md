# 0006 — Expose modules through Contracts and composition

- Status: Accepted
- Date: 2026-08-03

## Context

The Courses implementation uses one project with internal layers represented by namespaces. Public CLR types are required for MVC discovery and dependency injection, so C# accessibility alone cannot express the intended module boundary.

Future modules need a stable way to consume Courses without referencing its persistence, domain model, use cases, or Controllers.

## Decision

Give the module two project-level surfaces:

- `Academy.Courses.Contracts` contains the public data contracts allowed across modules;
- `Academy.Courses` contains the implementation and exposes only `AddCoursesModule(...)` to the API composition root.

Architecture tests enforce namespace dependencies inside the implementation and constrain API references to the composition entry point. Future module projects may reference Contracts, never the Courses implementation.

## Consequences

- Project references provide the cross-module compiler boundary.
- Namespace architecture tests protect layers inside the implementation assembly.
- A type being `public` does not automatically make it an inter-module contract.
- Contracts must remain deliberately small and independent of EF Core and ASP.NET Core.
