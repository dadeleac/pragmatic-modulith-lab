using Academy.Notifications.Contracts;
using Academy.Notifications.Data;

namespace Academy.Notifications.Services;

public sealed class NotificationService(
    NotificationRepository repository,
    TimeProvider timeProvider) : IEnrollmentNotifications
{
    public async Task<NotificationDeliveryOutcome> DeliverAsync(
        EnrollmentNotificationMessage message,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        var createdAtUtc = NormalizeTimestamp(timeProvider.GetUtcNow());
        var notification = new Notification(
            Guid.CreateVersion7(createdAtUtc),
            message.MessageId,
            message.EnrollmentId,
            message.LearnerId,
            message.CourseId,
            createdAtUtc);

        return await repository.TryAddAsync(notification, cancellationToken)
            ? NotificationDeliveryOutcome.Delivered
            : NotificationDeliveryOutcome.AlreadyDelivered;
    }

    public async Task<NotificationDto> GetByEnrollmentAsync(
        Guid enrollmentId,
        CancellationToken cancellationToken) =>
        await repository.FindByEnrollmentAsync(enrollmentId, cancellationToken)
        ?? throw new NotificationNotFoundException(enrollmentId);

    private static DateTimeOffset NormalizeTimestamp(DateTimeOffset timestamp)
    {
        var utcTimestamp = timestamp.ToUniversalTime();
        return utcTimestamp.AddTicks(-(utcTimestamp.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
