using Academy.Courses.Domain;

namespace Academy.Courses.Application.CreateCourse;

public interface ICreateCoursePersistence
{
    Task<bool> TryAddAsync(Course course, CancellationToken cancellationToken);
}
