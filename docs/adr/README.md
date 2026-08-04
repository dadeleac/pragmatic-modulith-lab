# Architecture decision records

ADRs capture the decision made by the current executable baseline. They are not universal recommendations and may be superseded by later lab releases.

- [0001 — Use an executable architecture lab](0001-executable-architecture-lab.md)
- [0002 — Use pragmatic Clean Architecture inside a module](0002-pragmatic-clean-architecture.md)
- [0003 — Use direct use-case invocation as the Lab 01 baseline](0003-direct-use-case-invocation.md)
- [0004 — Let the first module own its DbContext and migrations](0004-module-owned-dbcontext-and-migrations.md)
- [0005 — Introduce ports only at external boundaries](0005-ports-at-external-boundaries.md)
- [0006 — Expose modules through Contracts and composition](0006-module-boundaries.md)
- [0007 — Coordinate module writes with an explicit PostgreSQL transaction](0007-coordinate-module-writes-with-an-explicit-transaction.md)
- [0008 — Reuse structural rules only in architecture tests](0008-test-only-architecture-rule-reuse.md)
- [0009 — Keep storage and layering owned by each module](0009-keep-storage-and-layering-owned-by-each-module.md)
- [0010 — Normalize persisted timestamps to PostgreSQL microseconds](0010-normalize-postgresql-timestamps-to-microseconds.md)
- [0011 — Use a simple n-layer architecture for Notifications](0011-use-simple-n-layer-notifications.md)
- [0012 — Use a typed transactional outbox for enrollment notifications](0012-use-typed-enrollment-notification-outbox.md)
- [0013 — Make notification delivery idempotent](0013-make-notification-delivery-idempotent.md)
- [0014 — Separate informational cross-schema reads from write decisions](0014-separate-informational-cross-schema-reads-from-write-decisions.md)
- [0015 — Use an EF read context as the cross-schema baseline](0015-use-an-ef-read-context-as-the-cross-schema-baseline.md)
