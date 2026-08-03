using Academy.Learners.Application.GetLearnerById;
using Academy.Learners.Application.ListLearners;
using Academy.Learners.Contracts;
using Academy.Learners.Domain;

namespace Academy.Learners.UnitTests.Application;

public sealed class QueryUseCaseTests
{
    [Fact]
    public async Task GetById_returns_the_reader_projection()
    {
        var expected = Learner();
        var reader = new StubGetLearnerReader(expected);
        var useCase = new GetLearnerByIdUseCase(reader);
        using var cancellation = new CancellationTokenSource();

        var result = await useCase.ExecuteAsync(
            new GetLearnerByIdQuery(expected.Id),
            cancellation.Token);

        Assert.Same(expected, result);
        Assert.Equal(cancellation.Token, reader.CancellationToken);
    }

    [Fact]
    public async Task GetById_reports_a_missing_learner()
    {
        var learnerId = Guid.CreateVersion7();
        var useCase = new GetLearnerByIdUseCase(new StubGetLearnerReader(null));

        var exception = await Assert.ThrowsAsync<LearnerNotFoundException>(() =>
            useCase.ExecuteAsync(
                new GetLearnerByIdQuery(learnerId),
                TestContext.Current.CancellationToken));

        Assert.Contains(learnerId.ToString(), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task List_passes_pagination_to_the_reader()
    {
        var expected = new LearnerPage([Learner()], 2, 10, 11);
        var reader = new StubListLearnersReader(expected);
        var useCase = new ListLearnersUseCase(reader);
        using var cancellation = new CancellationTokenSource();

        var result = await useCase.ExecuteAsync(
            new ListLearnersQuery(2, 10),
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
        var useCase = new ListLearnersUseCase(new StubListLearnersReader(
            new LearnerPage([], 1, 20, 0)));

        await Assert.ThrowsAsync<LearnerValidationException>(() =>
            useCase.ExecuteAsync(
                new ListLearnersQuery(page, pageSize),
                TestContext.Current.CancellationToken));
    }

    private static LearnerDto Learner() => new(
        Guid.CreateVersion7(),
        "ada@example.com",
        "Ada Lovelace",
        DateTimeOffset.UtcNow);

    private sealed class StubGetLearnerReader(LearnerDto? learner) : IGetLearnerByIdReader
    {
        public CancellationToken CancellationToken { get; private set; }

        public Task<LearnerDto?> FindAsync(
            Guid learnerId,
            CancellationToken cancellationToken)
        {
            CancellationToken = cancellationToken;
            return Task.FromResult(learner);
        }
    }

    private sealed class StubListLearnersReader(LearnerPage page) : IListLearnersReader
    {
        public int Page { get; private set; }

        public int PageSize { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<LearnerPage> ReadAsync(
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
