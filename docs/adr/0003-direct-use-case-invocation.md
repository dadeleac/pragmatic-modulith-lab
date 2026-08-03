# 0003 — Use direct use-case invocation as the Lab 01 baseline

- Status: Accepted for Lab 01
- Date: 2026-08-03

## Context

CQRS separates commands and queries; it does not prescribe how an application dispatches them.
Lab 01 needs a small, visible call path so readers can follow a request and evaluate the cost of
cross-cutting behavior before choosing an application pipeline.

## Decision

Controllers inject and invoke concrete classes:

- `CreateCourseUseCase`;
- `GetCourseByIdUseCase`;
- `ListCoursesUseCase`.

Each exposes `ExecuteAsync(input, cancellationToken)`. Commands, queries, projections, and read/write
persistence paths remain separate. HTTP-level logging and error handling use middleware and
`IExceptionHandler`.

## Consequences

- The call path is explicit and easy to debug.
- Unit tests exercise use cases directly.
- Lab 01 does not carry a generic dispatching dependency or pipeline.
- A cross-cutting concern that must wrap every Application use case has no generic interception point.
- A later lab can compare explicit handling, use-case-specific interfaces, `IUseCase<TInput,TOutput>`,
  decorators, and a mediator using measured code rather than hypothetical arguments.
