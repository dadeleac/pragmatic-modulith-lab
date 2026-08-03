namespace Academy.Courses.Application.CreateCourse;

public sealed class CourseCodeConflictException(string code)
    : Exception($"A course with code '{code}' already exists.");
