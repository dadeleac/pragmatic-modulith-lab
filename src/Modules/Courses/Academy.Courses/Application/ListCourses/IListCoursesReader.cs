using Academy.Courses.Contracts;

namespace Academy.Courses.Application.ListCourses;

public interface IListCoursesReader
{
    Task<CoursePage> ReadAsync(int page, int pageSize, CancellationToken cancellationToken);
}
