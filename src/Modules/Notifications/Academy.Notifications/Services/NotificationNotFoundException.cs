namespace Academy.Notifications.Services;

public sealed class NotificationNotFoundException(Guid enrollmentId)
    : Exception($"Notification for enrollment '{enrollmentId}' was not found.");
