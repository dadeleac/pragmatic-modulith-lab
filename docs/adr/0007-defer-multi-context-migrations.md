# 0007 — Defer the multi-context migration decision

- Status: Accepted for Lab 01
- Date: 2026-08-03

## Context

Three database-context strategies are relevant to the larger laboratory:

- one runtime and migration context for the whole application;
- one runtime context and migration history per module;
- one runtime context per module plus a centralized migration context.

Lab 01 has only `CoursesDbContext`. It cannot expose cross-context transaction coordination, centralized-model drift, or the operational cost of multiple migration histories.

## Decision

Do not select A, B, or C from a one-context baseline. Keep module-owned runtime migrations for Courses and revisit the choice when Enrollments introduces the first use case that writes through more than one module context.

Build the alternatives in frozen `experiment/*` branches. Compare them with executable tests for atomicity, boundary enforcement, model drift, migration ordering, and deployment operation. Promote only one result to `main`.

## Consequences

- Lab 01 makes no unsupported claim about multi-context atomicity.
- No transaction coordinator or centralized migration model is added prematurely.
- The eventual decision will have a larger implementation cost but measurable evidence.
- Documentation must distinguish the current single-context fact from the future experiment.
