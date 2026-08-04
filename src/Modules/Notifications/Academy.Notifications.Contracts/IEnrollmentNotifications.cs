namespace Academy.Notifications.Contracts;

public interface IEnrollmentNotifications
{
    Task<NotificationDeliveryOutcome> DeliverAsync(
        EnrollmentNotificationMessage message,
        CancellationToken cancellationToken);
}
