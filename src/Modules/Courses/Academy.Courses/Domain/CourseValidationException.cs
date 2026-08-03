namespace Academy.Courses.Domain;

public sealed class CourseValidationException(string message) : Exception(message);
