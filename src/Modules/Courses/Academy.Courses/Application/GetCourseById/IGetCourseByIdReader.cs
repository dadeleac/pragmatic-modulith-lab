using Academy.Courses.Contracts;

namespace Academy.Courses.Application.GetCourseById;

public interface IGetCourseByIdReader
{
    Task<CourseDto?> FindAsync(Guid courseId, CancellationToken cancellationToken);
}
