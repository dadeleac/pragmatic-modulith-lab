namespace Academy.Courses.Contracts;

public sealed record CourseDto(
    Guid Id,
    string Code,
    string Title,
    int Capacity,
    int AvailableSeats,
    DateTimeOffset CreatedAtUtc);
