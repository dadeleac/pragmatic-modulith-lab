namespace Academy.Enrollments.Application.EnrollLearner;

public sealed record EnrollLearnerCommand(Guid LearnerId, Guid CourseId);
