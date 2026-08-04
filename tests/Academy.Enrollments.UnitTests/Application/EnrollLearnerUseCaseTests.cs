using Academy.Courses.Contracts;
using Academy.Enrollments.Application;
using Academy.Enrollments.Application.EnrollLearner;
using Academy.Enrollments.Domain;
using Academy.Learners.Contracts;
using Academy.Notifications.Contracts;

namespace Academy.Enrollments.UnitTests.Application;

public sealed class EnrollLearnerUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 4, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Execute_creates_enrollment_after_learner_and_reservation_succeed()
    {
        var learnerId = Guid.CreateVersion7();
        var courseId = Guid.CreateVersion7();
        var persistence = new FakeEnrollmentPersistence(wasAdded: true);
        var reservations = new FakeReservations(ReserveCourseSeatOutcome.Reserved);
        var transaction = new FakeTransactionRunner();
        var useCase = CreateUseCase(
            learnerId,
            persistence,
            reservations,
            transaction,
            learnerExists: true);

        var result = await useCase.ExecuteAsync(
            new EnrollLearnerCommand(learnerId, courseId),
            TestContext.Current.CancellationToken);

        Assert.Equal(learnerId, result.LearnerId);
        Assert.Equal(courseId, result.CourseId);
        Assert.Equal(7, result.Id.Version);
        Assert.Equal(Now, result.EnrolledAtUtc);
        Assert.NotNull(persistence.Enrollment);
        Assert.True(transaction.WasExecuted);
    }

    [Fact]
    public async Task Execute_reports_learner_not_found_without_reserving_or_inserting()
    {
        var persistence = new FakeEnrollmentPersistence(wasAdded: true);
        var reservations = new FakeReservations(ReserveCourseSeatOutcome.Reserved);
        var useCase = CreateUseCase(
            Guid.CreateVersion7(),
            persistence,
            reservations,
            new FakeTransactionRunner(),
            learnerExists: false);

        await Assert.ThrowsAsync<EnrollmentLearnerNotFoundException>(() =>
            useCase.ExecuteAsync(
                new EnrollLearnerCommand(Guid.CreateVersion7(), Guid.CreateVersion7()),
                TestContext.Current.CancellationToken));

        Assert.False(reservations.WasCalled);
        Assert.Null(persistence.Enrollment);
    }

    [Theory]
    [InlineData(ReserveCourseSeatOutcome.CourseNotFound, typeof(EnrollmentCourseNotFoundException))]
    [InlineData(ReserveCourseSeatOutcome.CourseFull, typeof(EnrollmentCourseFullException))]
    public async Task Execute_translates_reservation_outcomes(
        ReserveCourseSeatOutcome outcome,
        Type expectedException)
    {
        var persistence = new FakeEnrollmentPersistence(wasAdded: true);
        var useCase = CreateUseCase(
            Guid.CreateVersion7(),
            persistence,
            new FakeReservations(outcome),
            new FakeTransactionRunner(),
            learnerExists: true);

        var exception = await Record.ExceptionAsync(() => useCase.ExecuteAsync(
            new EnrollLearnerCommand(Guid.CreateVersion7(), Guid.CreateVersion7()),
            TestContext.Current.CancellationToken));

        Assert.IsType(expectedException, exception);
        Assert.Null(persistence.Enrollment);
    }

    [Fact]
    public async Task Execute_rejects_an_unknown_reservation_outcome_without_inserting()
    {
        var persistence = new FakeEnrollmentPersistence(wasAdded: true);
        var transaction = new FakeTransactionRunner();
        var useCase = CreateUseCase(
            Guid.CreateVersion7(),
            persistence,
            new FakeReservations((ReserveCourseSeatOutcome)int.MaxValue),
            transaction,
            learnerExists: true);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            useCase.ExecuteAsync(
                new EnrollLearnerCommand(Guid.CreateVersion7(), Guid.CreateVersion7()),
                TestContext.Current.CancellationToken));

        Assert.Contains("Unsupported course seat reservation outcome", exception.Message);
        Assert.Same(exception, transaction.CallbackException);
        Assert.Null(persistence.Enrollment);
    }

    [Fact]
    public async Task Execute_turns_duplicate_into_an_exception_inside_the_callback()
    {
        var transaction = new FakeTransactionRunner();
        var useCase = CreateUseCase(
            Guid.CreateVersion7(),
            new FakeEnrollmentPersistence(wasAdded: false),
            new FakeReservations(ReserveCourseSeatOutcome.Reserved),
            transaction,
            learnerExists: true);

        await Assert.ThrowsAsync<DuplicateEnrollmentException>(() => useCase.ExecuteAsync(
            new EnrollLearnerCommand(Guid.CreateVersion7(), Guid.CreateVersion7()),
            TestContext.Current.CancellationToken));

        Assert.NotNull(transaction.CallbackException);
    }

    [Fact]
    public async Task Execute_propagates_the_same_cancellation_token_to_the_callback()
    {
        using var cancellation = new CancellationTokenSource();
        var transaction = new FakeTransactionRunner();
        var learnerDirectory = new FakeLearnerDirectory(true);
        var reservations = new FakeReservations(ReserveCourseSeatOutcome.Reserved);
        var persistence = new FakeEnrollmentPersistence(wasAdded: true);
        var useCase = new EnrollLearnerUseCase(
            learnerDirectory,
            reservations,
            persistence,
            transaction,
            new FakeEnrollmentNotifications(),
            new StubTimeProvider(Now));

        await useCase.ExecuteAsync(
            new EnrollLearnerCommand(Guid.CreateVersion7(), Guid.CreateVersion7()),
            cancellation.Token);

        Assert.Equal(cancellation.Token, transaction.CancellationToken);
        Assert.Equal(cancellation.Token, learnerDirectory.CancellationToken);
        Assert.Equal(cancellation.Token, reservations.CancellationToken);
        Assert.Equal(cancellation.Token, persistence.CancellationToken);
    }

    [Fact]
    public async Task Direct_delivery_failure_happens_after_the_enrollment_commits()
    {
        var persistence = new FakeEnrollmentPersistence(wasAdded: true);
        var transaction = new FakeTransactionRunner();
        var notifications = new FakeEnrollmentNotifications(
            new InvalidOperationException("Notifications unavailable"));
        var useCase = new EnrollLearnerUseCase(
            new FakeLearnerDirectory(true),
            new FakeReservations(ReserveCourseSeatOutcome.Reserved),
            persistence,
            transaction,
            notifications,
            new StubTimeProvider(Now));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            useCase.ExecuteAsync(
                new EnrollLearnerCommand(Guid.CreateVersion7(), Guid.CreateVersion7()),
                TestContext.Current.CancellationToken));

        Assert.Equal("Notifications unavailable", exception.Message);
        Assert.NotNull(persistence.Enrollment);
        Assert.True(transaction.CommitCompleted);
        Assert.NotNull(notifications.Message);
    }

    private static EnrollLearnerUseCase CreateUseCase(
        Guid learnerId,
        FakeEnrollmentPersistence persistence,
        FakeReservations reservations,
        FakeTransactionRunner transaction,
        bool learnerExists)
    {
        return new EnrollLearnerUseCase(
            new FakeLearnerDirectory(learnerExists),
            reservations,
            persistence,
            transaction,
            new FakeEnrollmentNotifications(),
            new StubTimeProvider(Now));
    }

    private sealed class StubTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class FakeLearnerDirectory(bool exists) : ILearnerDirectory
    {
        public CancellationToken CancellationToken { get; private set; }

        public Task<bool> ExistsAsync(Guid learnerId, CancellationToken cancellationToken)
        {
            CancellationToken = cancellationToken;
            return Task.FromResult(exists);
        }
    }

    private sealed class FakeReservations(ReserveCourseSeatOutcome outcome) : ICourseSeatReservations
    {
        public bool WasCalled { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<ReserveCourseSeatOutcome> ReserveAsync(Guid courseId, CancellationToken cancellationToken)
        {
            WasCalled = true;
            CancellationToken = cancellationToken;
            return Task.FromResult(outcome);
        }
    }

    private sealed class FakeEnrollmentPersistence(bool wasAdded) : IEnrollLearnerPersistence
    {
        public Enrollment? Enrollment { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<bool> TryAddAsync(Enrollment enrollment, CancellationToken cancellationToken)
        {
            Enrollment = wasAdded ? enrollment : null;
            CancellationToken = cancellationToken;
            return Task.FromResult(wasAdded);
        }

    }

    private sealed class FakeTransactionRunner : IEnrollmentTransactionRunner
    {
        public bool WasExecuted { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Exception? CallbackException { get; private set; }

        public bool CommitCompleted { get; private set; }

        public async Task<TResult> ExecuteAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            CancellationToken cancellationToken)
        {
            WasExecuted = true;
            CancellationToken = cancellationToken;

            try
            {
                var result = await operation(cancellationToken);
                CommitCompleted = true;
                return result;
            }
            catch (Exception exception)
            {
                CallbackException = exception;
                throw;
            }
        }
    }

    private sealed class FakeEnrollmentNotifications(Exception? exception = null)
        : IEnrollmentNotifications
    {
        public EnrollmentNotificationMessage? Message { get; private set; }

        public Task<NotificationDeliveryOutcome> DeliverAsync(
            EnrollmentNotificationMessage message,
            CancellationToken cancellationToken)
        {
            Message = message;
            return exception is null
                ? Task.FromResult(NotificationDeliveryOutcome.Delivered)
                : Task.FromException<NotificationDeliveryOutcome>(exception);
        }
    }
}
