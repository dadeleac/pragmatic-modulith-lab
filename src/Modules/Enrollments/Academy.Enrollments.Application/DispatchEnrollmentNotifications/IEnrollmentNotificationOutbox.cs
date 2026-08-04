namespace Academy.Enrollments.Application.DispatchEnrollmentNotifications;

public interface IEnrollmentNotificationOutbox
{
    Task<IReadOnlyList<PendingEnrollmentNotification>> GetPendingAsync(
        int batchSize,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken);

    Task MarkProcessedAsync(
        Guid messageId,
        DateTimeOffset processedAtUtc,
        CancellationToken cancellationToken);

    Task MarkFailedAsync(
        Guid messageId,
        int attemptCount,
        DateTimeOffset nextAttemptAtUtc,
        string errorType,
        CancellationToken cancellationToken);
}
