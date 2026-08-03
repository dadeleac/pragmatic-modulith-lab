# 0007 — Defer the multi-context migration decision

- Status: Accepted through Lab 02
- Date: 2026-08-03

## Context

Three database-context strategies are relevant to the larger laboratory:

- one runtime and migration context for the whole application;
- one runtime context and migration history per module;
- one runtime context per module plus a centralized migration context.

Lab 01 had only `CoursesDbContext`. Lab 02 adds `LearnersDbContext`, a separate schema, migration history, and Aspire migration resource. This makes the operational shape of decentralized migrations observable, but Courses and Learners remain independent: no use case reads or writes through both contexts.

Two contexts alone still cannot expose transaction coordination, partial-commit failure, or the model-drift risk of a centralized migration context. Selecting a strategy now would move the decision earlier without adding the failure scenario that distinguishes the alternatives.

## Decision

Keep module-owned runtime migrations and histories for Courses and Learners. Do not interpret this Lab 02 baseline as the final selection of A, B, or C. Revisit the choice when Enrollments introduces the first use case that writes through more than one module context.

Build the alternatives in frozen `experiment/*` branches. Compare them with executable tests for atomicity, boundary enforcement, model drift, migration ordering, and deployment operation. Promote only one result to `main`.

## Consequences

- Lab 02 demonstrates independent contexts and migration operation, not multi-context atomicity.
- No transaction coordinator or centralized migration model is added prematurely.
- The eventual decision will have a larger implementation cost but measurable evidence.
- Documentation must distinguish the existence of two contexts from participation in one transaction.
