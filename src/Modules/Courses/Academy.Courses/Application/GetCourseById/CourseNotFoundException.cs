namespace Academy.Courses.Application.GetCourseById;

public sealed class CourseNotFoundException(Guid courseId)
    : Exception($"Course '{courseId}' was not found.");
