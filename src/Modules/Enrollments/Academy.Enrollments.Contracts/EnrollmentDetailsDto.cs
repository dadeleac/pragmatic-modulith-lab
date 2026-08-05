namespace Academy.Enrollments.Contracts;

public sealed record EnrollmentDetailsDto(
    Guid Id,
    DateTimeOffset EnrolledAtUtc,
    Guid LearnerId,
    string LearnerEmail,
    string LearnerName,
    Guid CourseId,
    string CourseCode,
    string CourseTitle);
