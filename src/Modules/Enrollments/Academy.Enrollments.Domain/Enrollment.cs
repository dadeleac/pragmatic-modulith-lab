namespace Academy.Enrollments.Domain;

public sealed class Enrollment
{
    private Enrollment()
    {
    }

    private Enrollment(
        Guid id,
        Guid learnerId,
        Guid courseId,
        DateTimeOffset enrolledAtUtc)
    {
        Id = id;
        LearnerId = learnerId;
        CourseId = courseId;
        EnrolledAtUtc = enrolledAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid LearnerId { get; private set; }

    public Guid CourseId { get; private set; }

    public DateTimeOffset EnrolledAtUtc { get; private set; }

    public static Enrollment Create(
        Guid id,
        Guid learnerId,
        Guid courseId,
        DateTimeOffset enrolledAtUtc)
    {
        if (id == Guid.Empty)
        {
            throw new EnrollmentValidationException("An enrollment identifier is required.");
        }

        if (learnerId == Guid.Empty)
        {
            throw new EnrollmentValidationException("A learner identifier is required.");
        }

        if (courseId == Guid.Empty)
        {
            throw new EnrollmentValidationException("A course identifier is required.");
        }

        return new Enrollment(
            id,
            learnerId,
            courseId,
            NormalizeTimestamp(enrolledAtUtc));
    }

    private static DateTimeOffset NormalizeTimestamp(DateTimeOffset timestamp)
    {
        var utcTimestamp = timestamp.ToUniversalTime();
        var subMicrosecondTicks =
            utcTimestamp.Ticks % TimeSpan.TicksPerMicrosecond;

        return utcTimestamp.AddTicks(-subMicrosecondTicks);
    }
}
