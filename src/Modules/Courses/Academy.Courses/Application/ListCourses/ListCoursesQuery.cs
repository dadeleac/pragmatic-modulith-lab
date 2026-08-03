namespace Academy.Courses.Application.ListCourses;

public sealed record ListCoursesQuery(
    int Page = ListCoursesQuery.DefaultPage,
    int PageSize = ListCoursesQuery.DefaultPageSize)
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MinimumPage = 1;
    public const int MinimumPageSize = 1;
    public const int MaximumPageSize = 100;
}
