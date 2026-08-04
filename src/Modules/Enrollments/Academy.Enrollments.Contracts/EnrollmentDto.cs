namespace Academy.Enrollments.Contracts;

public sealed record EnrollmentDto(
    Guid Id,
    Guid LearnerId,
    Guid CourseId,
    DateTimeOffset EnrolledAtUtc);
