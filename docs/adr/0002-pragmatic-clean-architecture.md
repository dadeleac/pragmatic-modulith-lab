# 0002 — Use pragmatic Clean Architecture inside a module

- Status: Accepted
- Date: 2026-08-03

## Context

Clean Architecture, Onion Architecture, and Ports and Adapters share the important dependency rule but emphasize different vocabulary. Combining all three labels would make the design sound more sophisticated without making it clearer.

The Courses module needs navigable use cases, protection from EF and ASP.NET dependencies, and enough structure to demonstrate architectural tests without creating one project per layer.

## Decision

Describe the module as **pragmatic Clean Architecture organized by use cases and vertical slices**.

- Domain contains the model and invariants.
- Application contains commands, queries, concrete use cases, and required output ports.
- Infrastructure implements persistence ports with EF Core and PostgreSQL.
- Presentation contains Controllers and HTTP error translation.
- Contracts is the only project intended for cross-module references.

Ports are introduced only when Application must invert a dependency on an external concern. Architecture tests enforce namespace dependencies inside the single implementation project.

## Consequences

- Presentation can depend directly on a concrete Application use case without violating the dependency rule.
- Application does not know EF Core, PostgreSQL, MVC, or Problem Details.
- Infrastructure depends inward on Application and Domain.
- Some implementation types must be public for Controller constructor injection. The project-reference rule, not the C# `public` keyword, defines the module's external contract.
- Namespace rules require automated tests because folders inside one assembly are not compiler boundaries.
