namespace Academy.Enrollments.Infrastructure.Persistence.ReadModels;

internal sealed class CourseReadModel
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
}
