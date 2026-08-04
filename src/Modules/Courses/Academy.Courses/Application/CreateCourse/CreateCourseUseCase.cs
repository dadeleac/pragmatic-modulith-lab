using Academy.Courses.Contracts;
using Academy.Courses.Domain;

namespace Academy.Courses.Application.CreateCourse;

public sealed class CreateCourseUseCase(
    ICreateCoursePersistence persistence,
    TimeProvider timeProvider)
{
    public async Task<CourseDto> ExecuteAsync(
        CreateCourseCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var now = timeProvider.GetUtcNow();
        var course = Course.Create(
            Guid.CreateVersion7(now),
            command.Code,
            command.Title,
            command.Capacity,
            now);

        var wasAdded = await persistence.TryAddAsync(course, cancellationToken);

        if (!wasAdded)
        {
            throw new CourseCodeConflictException(course.Code);
        }

        return new CourseDto(
            course.Id,
            course.Code,
            course.Title,
            course.Capacity,
            course.AvailableSeats,
            course.CreatedAtUtc);
    }
}
