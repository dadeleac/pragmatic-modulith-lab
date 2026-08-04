using Academy.Courses.Application.CreateCourse;
using Academy.Courses.Domain;

namespace Academy.Courses.UnitTests.Application;

public sealed class CreateCourseUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 3, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Execute_creates_and_persists_a_course()
    {
        var persistence = new StubCreateCoursePersistence(wasAdded: true);
        var useCase = new CreateCourseUseCase(persistence, new StubTimeProvider(Now));
        using var cancellation = new CancellationTokenSource();

        var result = await useCase.ExecuteAsync(
            new CreateCourseCommand("net-101", "Pragmatic architecture", 30),
            cancellation.Token);

        Assert.Equal(7, result.Id.Version);
        Assert.Equal("NET-101", result.Code);
        Assert.Equal("Pragmatic architecture", result.Title);
        Assert.Equal(30, result.Capacity);
        Assert.Equal(30, result.AvailableSeats);
        Assert.Equal(Now, result.CreatedAtUtc);
        Assert.NotNull(persistence.Course);
        Assert.Equal(result.Id, persistence.Course.Id);
        Assert.Equal(cancellation.Token, persistence.CancellationToken);
    }

    [Fact]
    public async Task Execute_reports_a_code_conflict()
    {
        var persistence = new StubCreateCoursePersistence(wasAdded: false);
        var useCase = new CreateCourseUseCase(persistence, new StubTimeProvider(Now));

        var exception = await Assert.ThrowsAsync<CourseCodeConflictException>(() =>
            useCase.ExecuteAsync(
                new CreateCourseCommand("NET-101", "Pragmatic architecture", 30),
                TestContext.Current.CancellationToken));

        Assert.Contains("NET-101", exception.Message, StringComparison.Ordinal);
    }

    private sealed class StubCreateCoursePersistence(bool wasAdded) : ICreateCoursePersistence
    {
        public Course? Course { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<bool> TryAddAsync(Course course, CancellationToken cancellationToken)
        {
            Course = course;
            CancellationToken = cancellationToken;
            return Task.FromResult(wasAdded);
        }
    }

    private sealed class StubTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
