namespace Academy.Notifications.Contracts;

public sealed record NotificationDto(
    Guid Id,
    Guid SourceMessageId,
    Guid EnrollmentId,
    Guid LearnerId,
    Guid CourseId,
    DateTimeOffset CreatedAtUtc);
