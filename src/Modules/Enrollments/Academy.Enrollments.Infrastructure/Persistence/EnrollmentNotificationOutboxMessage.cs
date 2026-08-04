namespace Academy.Enrollments.Infrastructure.Persistence;

internal sealed class EnrollmentNotificationOutboxMessage
{
    private EnrollmentNotificationOutboxMessage()
    {
    }

    internal EnrollmentNotificationOutboxMessage(
        Guid messageId,
        Guid enrollmentId,
        Guid learnerId,
        Guid courseId,
        DateTimeOffset enrolledAtUtc)
    {
        MessageId = messageId;
        EnrollmentId = enrollmentId;
        LearnerId = learnerId;
        CourseId = courseId;
        EnrolledAtUtc = NormalizeTimestamp(enrolledAtUtc);
        NextAttemptAtUtc = EnrolledAtUtc;
    }

    public Guid MessageId { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid LearnerId { get; private set; }
    public Guid CourseId { get; private set; }
    public DateTimeOffset EnrolledAtUtc { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTimeOffset NextAttemptAtUtc { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public string? LastError { get; private set; }

    internal void MarkProcessed(DateTimeOffset processedAtUtc)
    {
        ProcessedAtUtc = NormalizeTimestamp(processedAtUtc);
        LastError = null;
    }

    internal void MarkFailed(int attemptCount, DateTimeOffset nextAttemptAtUtc, string errorType)
    {
        AttemptCount = attemptCount;
        NextAttemptAtUtc = NormalizeTimestamp(nextAttemptAtUtc);
        LastError = errorType;
    }

    private static DateTimeOffset NormalizeTimestamp(DateTimeOffset timestamp)
    {
        var utcTimestamp = timestamp.ToUniversalTime();
        return utcTimestamp.AddTicks(-(utcTimestamp.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
