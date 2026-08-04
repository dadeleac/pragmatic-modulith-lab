namespace Academy.Notifications.Data;

public sealed class Notification
{
    private Notification()
    {
    }

    public Notification(
        Guid id,
        Guid sourceMessageId,
        Guid enrollmentId,
        Guid learnerId,
        Guid courseId,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        SourceMessageId = sourceMessageId;
        EnrollmentId = enrollmentId;
        LearnerId = learnerId;
        CourseId = courseId;
        CreatedAtUtc = NormalizeTimestamp(createdAtUtc);
    }

    public Guid Id { get; private set; }
    public Guid SourceMessageId { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid LearnerId { get; private set; }
    public Guid CourseId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private static DateTimeOffset NormalizeTimestamp(DateTimeOffset timestamp)
    {
        var utcTimestamp = timestamp.ToUniversalTime();
        return utcTimestamp.AddTicks(-(utcTimestamp.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
