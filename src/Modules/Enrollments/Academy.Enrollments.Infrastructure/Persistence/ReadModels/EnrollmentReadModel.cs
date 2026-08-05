namespace Academy.Enrollments.Infrastructure.Persistence.ReadModels;

internal sealed class EnrollmentReadModel
{
    public Guid Id { get; set; }

    public Guid LearnerId { get; set; }

    public Guid CourseId { get; set; }

    public DateTimeOffset EnrolledAtUtc { get; set; }
}
