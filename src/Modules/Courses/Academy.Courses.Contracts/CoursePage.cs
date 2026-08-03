namespace Academy.Courses.Contracts;

public sealed record CoursePage(
    IReadOnlyList<CourseDto> Items,
    int Page,
    int PageSize,
    long TotalCount);
