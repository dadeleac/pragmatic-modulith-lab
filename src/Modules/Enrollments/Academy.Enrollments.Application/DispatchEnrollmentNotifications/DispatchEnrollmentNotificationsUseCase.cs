using Academy.Notifications.Contracts;
using Microsoft.Extensions.Logging;

namespace Academy.Enrollments.Application.DispatchEnrollmentNotifications;

public sealed partial class DispatchEnrollmentNotificationsUseCase(
    IEnrollmentNotificationOutbox outbox,
    IEnrollmentNotifications notifications,
    TimeProvider timeProvider,
    ILogger<DispatchEnrollmentNotificationsUseCase> logger)
{
    private const int BatchSize = 10;
    private static readonly TimeSpan MaximumRetryDelay = TimeSpan.FromMinutes(5);

    public async Task<int> ExecuteAsync(CancellationToken cancellationToken)
    {
        var messages = await outbox.GetPendingAsync(
            BatchSize,
            timeProvider.GetUtcNow(),
            cancellationToken);

        foreach (var pending in messages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            NotificationDeliveryOutcome outcome;
            try
            {
                outcome = await notifications.DeliverAsync(
                    pending.Message,
                    cancellationToken);
                switch (outcome)
                {
                    case NotificationDeliveryOutcome.Delivered:
                    case NotificationDeliveryOutcome.AlreadyDelivered:
                        break;
                    default:
                        throw new InvalidOperationException(
                            $"Unsupported notification delivery outcome: {outcome}.");
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                var attempt = checked(pending.AttemptCount + 1);
                var nextAttemptAtUtc = timeProvider.GetUtcNow() + RetryDelay(attempt);
                LogDeliveryFailed(
                    logger,
                    pending.Message.MessageId,
                    pending.Message.EnrollmentId,
                    attempt,
                    nextAttemptAtUtc,
                    exception);
                await outbox.MarkFailedAsync(
                    pending.Message.MessageId,
                    attempt,
                    nextAttemptAtUtc,
                    exception.GetType().Name,
                    cancellationToken);
                continue;
            }

            await outbox.MarkProcessedAsync(
                pending.Message.MessageId,
                timeProvider.GetUtcNow(),
                cancellationToken);
            LogDeliveryCompleted(
                logger,
                pending.Message.MessageId,
                pending.Message.EnrollmentId,
                outcome);
        }

        return messages.Count;
    }

    private static TimeSpan RetryDelay(int attempt)
    {
        var seconds = Math.Min(Math.Pow(2, attempt - 1), MaximumRetryDelay.TotalSeconds);
        return TimeSpan.FromSeconds(seconds);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Enrollment notification {MessageId} for {EnrollmentId} completed with {Outcome}")]
    private static partial void LogDeliveryCompleted(
        ILogger logger,
        Guid messageId,
        Guid enrollmentId,
        NotificationDeliveryOutcome outcome);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Enrollment notification {MessageId} for {EnrollmentId} failed on attempt {Attempt}; next attempt at {NextAttemptAtUtc}")]
    private static partial void LogDeliveryFailed(
        ILogger logger,
        Guid messageId,
        Guid enrollmentId,
        int attempt,
        DateTimeOffset nextAttemptAtUtc,
        Exception exception);
}
