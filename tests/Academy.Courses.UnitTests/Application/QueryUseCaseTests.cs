using Academy.Courses.Application.GetCourseById;
using Academy.Courses.Application.ListCourses;
using Academy.Courses.Contracts;
using Academy.Courses.Domain;

namespace Academy.Courses.UnitTests.Application;

public sealed class QueryUseCaseTests
{
    [Fact]
    public async Task GetById_returns_the_reader_projection()
    {
        var expected = Course();
        var reader = new StubGetCourseReader(expected);
        var useCase = new GetCourseByIdUseCase(reader);
        using var cancellation = new CancellationTokenSource();

        var result = await useCase.ExecuteAsync(
            new GetCourseByIdQuery(expected.Id),
            cancellation.Token);

        Assert.Same(expected, result);
        Assert.Equal(cancellation.Token, reader.CancellationToken);
    }

    [Fact]
    public async Task GetById_reports_a_missing_course()
    {
        var courseId = Guid.CreateVersion7();
        var useCase = new GetCourseByIdUseCase(new StubGetCourseReader(null));

        var exception = await Assert.ThrowsAsync<CourseNotFoundException>(() =>
            useCase.ExecuteAsync(
                new GetCourseByIdQuery(courseId),
                TestContext.Current.CancellationToken));

        Assert.Contains(courseId.ToString(), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task List_passes_pagination_to_the_reader()
    {
        var expected = new CoursePage([Course()], 2, 10, 11);
        var reader = new StubListCoursesReader(expected);
        var useCase = new ListCoursesUseCase(reader);
        using var cancellation = new CancellationTokenSource();

        var result = await useCase.ExecuteAsync(
            new ListCoursesQuery(2, 10),
            cancellation.Token);

        Assert.Same(expected, result);
        Assert.Equal(2, reader.Page);
        Assert.Equal(10, reader.PageSize);
        Assert.Equal(cancellation.Token, reader.CancellationToken);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 2)]
    public async Task List_rejects_invalid_pagination(int page, int pageSize)
    {
        var useCase = new ListCoursesUseCase(new StubListCoursesReader(
            new CoursePage([], 1, 20, 0)));

        await Assert.ThrowsAsync<CourseValidationException>(() =>
            useCase.ExecuteAsync(
                new ListCoursesQuery(page, pageSize),
                TestContext.Current.CancellationToken));
    }

    private static CourseDto Course() => new(
        Guid.CreateVersion7(),
        "NET-101",
        "Pragmatic architecture",
        30,
        30,
        DateTimeOffset.UtcNow);

    private sealed class StubGetCourseReader(CourseDto? course) : IGetCourseByIdReader
    {
        public CancellationToken CancellationToken { get; private set; }

        public Task<CourseDto?> FindAsync(Guid courseId, CancellationToken cancellationToken)
        {
            CancellationToken = cancellationToken;
            return Task.FromResult(course);
        }
    }

    private sealed class StubListCoursesReader(CoursePage page) : IListCoursesReader
    {
        public int Page { get; private set; }

        public int PageSize { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<CoursePage> ReadAsync(
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken)
        {
            Page = pageNumber;
            PageSize = pageSize;
            CancellationToken = cancellationToken;
            return Task.FromResult(page);
        }
    }
}
