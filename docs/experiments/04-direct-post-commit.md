# Lab 04 experiment — direct post-commit notification

This branch calls `IEnrollmentNotifications.DeliverAsync` only after the enrollment transaction has committed.

Run the executable proof with:

```bash
dotnet test tests/Academy.Enrollments.UnitTests -- \
  --filter-method Academy.Enrollments.UnitTests.Application.EnrollLearnerUseCaseTests.Direct_delivery_failure_happens_after_the_enrollment_commits
```

The fake notification service fails after the transaction runner records its commit. The request therefore fails even though the enrollment was inserted and the course seat was consumed. A client retry then conflicts with the existing enrollment while the notification is still absent.

Catching the exception would preserve `201 Created`, but would silently lose the notification. The final Lab 04 branch replaces this experiment with a typed transactional outbox.
