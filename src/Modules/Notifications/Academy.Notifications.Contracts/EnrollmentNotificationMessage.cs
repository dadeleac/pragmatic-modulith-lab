namespace Academy.Notifications.Contracts;

public sealed record EnrollmentNotificationMessage(
    Guid MessageId,
    Guid EnrollmentId,
    Guid LearnerId,
    Guid CourseId,
    DateTimeOffset EnrolledAtUtc);
