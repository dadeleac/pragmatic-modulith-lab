using Academy.Notifications.Contracts;

namespace Academy.Enrollments.Application.DispatchEnrollmentNotifications;

public sealed record PendingEnrollmentNotification(
    EnrollmentNotificationMessage Message,
    int AttemptCount);
