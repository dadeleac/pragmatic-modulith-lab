using Academy.Courses.Contracts;
using Academy.Courses.Domain;

namespace Academy.Courses.Application.ListCourses;

public sealed class ListCoursesUseCase(IListCoursesReader reader)
{
    public Task<CoursePage> ExecuteAsync(
        ListCoursesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < ListCoursesQuery.MinimumPage)
        {
            throw new CourseValidationException("Page must be greater than or equal to 1.");
        }

        if (query.PageSize is < ListCoursesQuery.MinimumPageSize or > ListCoursesQuery.MaximumPageSize)
        {
            throw new CourseValidationException("Page size must contain a value between 1 and 100.");
        }

        if ((long)(query.Page - 1) * query.PageSize > int.MaxValue)
        {
            throw new CourseValidationException("The requested page is too large.");
        }

        return reader.ReadAsync(query.Page, query.PageSize, cancellationToken);
    }
}
