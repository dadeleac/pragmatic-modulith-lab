namespace Academy.Courses.Contracts;

public sealed record CourseDto(
    Guid Id,
    string Code,
    string Title,
    DateTimeOffset CreatedAtUtc);
