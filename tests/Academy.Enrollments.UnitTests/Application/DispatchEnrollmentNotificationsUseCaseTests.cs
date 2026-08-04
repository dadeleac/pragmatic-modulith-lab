using Academy.Enrollments.Application.DispatchEnrollmentNotifications;
using Academy.Notifications.Contracts;
using Microsoft.Extensions.Logging.Abstractions;

namespace Academy.Enrollments.UnitTests.Application;

public sealed class DispatchEnrollmentNotificationsUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 4, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(NotificationDeliveryOutcome.Delivered)]
    [InlineData(NotificationDeliveryOutcome.AlreadyDelivered)]
    public async Task Execute_marks_successful_delivery_as_processed(
        NotificationDeliveryOutcome outcome)
    {
        var pending = CreatePending();
        var outbox = new FakeOutbox(pending);
        var notifications = new FakeNotifications([outcome]);
        var useCase = CreateUseCase(outbox, notifications);

        var count = await useCase.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, count);
        Assert.Equal([pending.Message.MessageId], outbox.Processed);
        Assert.Empty(outbox.Failures);
    }

    [Fact]
    public async Task Execute_schedules_retry_and_continues_sequentially()
    {
        var first = CreatePending(attemptCount: 2);
        var second = CreatePending();
        var outbox = new FakeOutbox(first, second);
        var notifications = new FakeNotifications([
            new InvalidOperationException(),
            NotificationDeliveryOutcome.Delivered
        ]);
        var useCase = CreateUseCase(outbox, notifications);

        await useCase.ExecuteAsync(TestContext.Current.CancellationToken);

        var failure = Assert.Single(outbox.Failures);
        Assert.Equal(first.Message.MessageId, failure.MessageId);
        Assert.Equal(3, failure.AttemptCount);
        Assert.Equal(Now.AddSeconds(4), failure.NextAttemptAtUtc);
        Assert.Equal(nameof(InvalidOperationException), failure.ErrorType);
        Assert.Equal([second.Message.MessageId], outbox.Processed);
        Assert.Equal(1, notifications.MaximumConcurrentCalls);
    }

    [Fact]
    public async Task Execute_propagates_cancellation_without_scheduling_retry()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var outbox = new FakeOutbox(CreatePending());
        var notifications = new FakeNotifications([]);
        var useCase = CreateUseCase(outbox, notifications);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            useCase.ExecuteAsync(cancellation.Token));

        Assert.Empty(outbox.Processed);
        Assert.Empty(outbox.Failures);
    }

    [Fact]
    public async Task Execute_schedules_retry_for_an_unknown_delivery_outcome()
    {
        var pending = CreatePending();
        var outbox = new FakeOutbox(pending);
        var notifications = new FakeNotifications([(NotificationDeliveryOutcome)int.MaxValue]);
        var useCase = CreateUseCase(outbox, notifications);

        await useCase.ExecuteAsync(TestContext.Current.CancellationToken);

        Assert.Empty(outbox.Processed);
        var failure = Assert.Single(outbox.Failures);
        Assert.Equal(pending.Message.MessageId, failure.MessageId);
        Assert.Equal(1, failure.AttemptCount);
        Assert.Equal(nameof(InvalidOperationException), failure.ErrorType);
    }

    [Fact]
    public async Task Execute_propagates_acknowledgement_failure_without_marking_delivery_failed()
    {
        var pending = CreatePending();
        var outbox = new FakeOutbox(pending)
        {
            MarkProcessedException = new InvalidOperationException("Acknowledgement unavailable.")
        };
        var notifications = new FakeNotifications([NotificationDeliveryOutcome.Delivered]);
        var useCase = CreateUseCase(outbox, notifications);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            useCase.ExecuteAsync(TestContext.Current.CancellationToken));

        Assert.Equal([pending.Message.MessageId], outbox.ProcessAttempts);
        Assert.Empty(outbox.Processed);
        Assert.Empty(outbox.Failures);
    }

    private static DispatchEnrollmentNotificationsUseCase CreateUseCase(
        FakeOutbox outbox,
        FakeNotifications notifications) =>
        new(
            outbox,
            notifications,
            new StubTimeProvider(Now),
            NullLogger<DispatchEnrollmentNotificationsUseCase>.Instance);

    private static PendingEnrollmentNotification CreatePending(int attemptCount = 0) =>
        new(
            new EnrollmentNotificationMessage(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                Now),
            attemptCount);

    private sealed class StubTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class FakeOutbox(params PendingEnrollmentNotification[] pending)
        : IEnrollmentNotificationOutbox
    {
        public List<Guid> Processed { get; } = [];
        public List<Guid> ProcessAttempts { get; } = [];
        public List<Failure> Failures { get; } = [];
        public Exception? MarkProcessedException { get; init; }

        public Task<IReadOnlyList<PendingEnrollmentNotification>> GetPendingAsync(
            int batchSize,
            DateTimeOffset nowUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PendingEnrollmentNotification>>(pending);

        public Task MarkProcessedAsync(
            Guid messageId,
            DateTimeOffset processedAtUtc,
            CancellationToken cancellationToken)
        {
            ProcessAttempts.Add(messageId);
            if (MarkProcessedException is not null)
            {
                throw MarkProcessedException;
            }

            Processed.Add(messageId);
            return Task.CompletedTask;
        }

        public Task MarkFailedAsync(
            Guid messageId,
            int attemptCount,
            DateTimeOffset nextAttemptAtUtc,
            string errorType,
            CancellationToken cancellationToken)
        {
            Failures.Add(new Failure(messageId, attemptCount, nextAttemptAtUtc, errorType));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeNotifications(Queue<object> results) : IEnrollmentNotifications
    {
        private int concurrentCalls;
        public int MaximumConcurrentCalls { get; private set; }

        public FakeNotifications(IEnumerable<object> results) : this(new Queue<object>(results))
        {
        }

        public async Task<NotificationDeliveryOutcome> DeliverAsync(
            EnrollmentNotificationMessage message,
            CancellationToken cancellationToken)
        {
            concurrentCalls++;
            MaximumConcurrentCalls = Math.Max(MaximumConcurrentCalls, concurrentCalls);
            await Task.Yield();
            try
            {
                var result = results.Dequeue();
                if (result is Exception exception)
                {
                    throw exception;
                }

                return (NotificationDeliveryOutcome)result;
            }
            finally
            {
                concurrentCalls--;
            }
        }
    }

    private sealed record Failure(
        Guid MessageId,
        int AttemptCount,
        DateTimeOffset NextAttemptAtUtc,
        string ErrorType);
}
