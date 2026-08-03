# 0005 — Introduce ports only at external boundaries

- Status: Accepted
- Date: 2026-08-03

## Context

An interface can invert a dependency, but it can also obscure a concrete operation without protecting any boundary. Creating interfaces for every use case, repository, or service would make this small baseline look uniform while leaving their purpose untested.

Application must remain independent of EF Core and PostgreSQL. Controllers, however, can call Application directly without crossing a technological boundary.

## Decision

Define an Application-owned port only when a use case requires an external capability:

- `ICreateCoursePersistence` for the write path;
- `IGetCourseByIdReader` for the single-item projection;
- `IListCoursesReader` for the paginated projection.

Infrastructure implements those ports. Concrete use cases have no interfaces, and there is no generic repository or custom unit of work. Manual fakes support unit tests but do not determine the production abstraction.

## Consequences

- Application cannot depend on EF Core or PostgreSQL types.
- Read and write persistence contracts remain specific to their use cases.
- The code has no uniform decorator seam around every use case.
- A new interface needs a boundary-based justification rather than a testing-only justification.
