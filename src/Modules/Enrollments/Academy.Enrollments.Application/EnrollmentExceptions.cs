namespace Academy.Enrollments.Application;

public sealed class EnrollmentApplicationValidationException(string message) : Exception(message);

public sealed class EnrollmentLearnerNotFoundException(Guid learnerId)
    : Exception($"Learner '{learnerId}' was not found.");

public sealed class EnrollmentCourseNotFoundException(Guid courseId)
    : Exception($"Course '{courseId}' was not found.");

public sealed class EnrollmentCourseFullException(Guid courseId)
    : Exception($"Course '{courseId}' has no available seats.");

public sealed class DuplicateEnrollmentException(Guid learnerId, Guid courseId)
    : Exception($"Learner '{learnerId}' is already enrolled in course '{courseId}'.");

public sealed class EnrollmentNotFoundException(Guid enrollmentId)
    : Exception($"Enrollment '{enrollmentId}' was not found.");
