namespace Academy.Enrollments.Domain;

public sealed class EnrollmentValidationException(string message) : Exception(message);
