namespace Academy.Courses.Application.CreateCourse;

public sealed record CreateCourseCommand(string? Code, string? Title, int Capacity);
