using Academy.Courses.Contracts;

namespace Academy.Courses.Application.GetCourseById;

public sealed class GetCourseByIdUseCase(IGetCourseByIdReader reader)
{
    public async Task<CourseDto> ExecuteAsync(
        GetCourseByIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return await reader.FindAsync(query.CourseId, cancellationToken)
            ?? throw new CourseNotFoundException(query.CourseId);
    }
}
