using Academy.Courses.Application.ReserveCourseSeat;
using Academy.Courses.Contracts;

namespace Academy.Courses.UnitTests.Application;

public sealed class ReserveCourseSeatUseCaseTests
{
    [Fact]
    public async Task Reserve_forwards_the_course_id_and_cancellation_token()
    {
        var courseId = Guid.CreateVersion7();
        var persistence = new StubPersistence(ReserveCourseSeatOutcome.Reserved);
        var useCase = new ReserveCourseSeatUseCase(persistence);
        using var cancellation = new CancellationTokenSource();

        var outcome = await useCase.ReserveAsync(courseId, cancellation.Token);

        Assert.Equal(ReserveCourseSeatOutcome.Reserved, outcome);
        Assert.Equal(courseId, persistence.CourseId);
        Assert.Equal(cancellation.Token, persistence.CancellationToken);
    }

    private sealed class StubPersistence(ReserveCourseSeatOutcome outcome) : IReserveCourseSeatPersistence
    {
        public Guid CourseId { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<ReserveCourseSeatOutcome> ReserveAsync(Guid courseId, CancellationToken cancellationToken)
        {
            CourseId = courseId;
            CancellationToken = cancellationToken;
            return Task.FromResult(outcome);
        }
    }
}
