using Academy.Enrollments.Application;
using Academy.Enrollments.Application.ListEnrollmentDetails;
using Academy.Enrollments.Contracts;

namespace Academy.Enrollments.UnitTests.Application;

public sealed class ListEnrollmentDetailsUseCaseTests
{
    [Fact]
    public async Task Execute_uses_default_pagination()
    {
        var reader = new StubReader();
        var useCase = new ListEnrollmentDetailsUseCase(reader);

        var result = await useCase.ExecuteAsync(
            new ListEnrollmentDetailsQuery(),
            TestContext.Current.CancellationToken);

        Assert.Equal(ListEnrollmentDetailsQuery.DefaultPage, result.Page);
        Assert.Equal(ListEnrollmentDetailsQuery.DefaultPageSize, result.PageSize);
        Assert.Equal(ListEnrollmentDetailsQuery.DefaultPage, reader.Page);
        Assert.Equal(ListEnrollmentDetailsQuery.DefaultPageSize, reader.PageSize);
    }

    [Fact]
    public async Task Execute_returns_reader_result_and_propagates_parameters_and_cancellation()
    {
        var expected = new EnrollmentDetailsPage(
            [new EnrollmentDetailsDto(
                Guid.CreateVersion7(),
                DateTimeOffset.UtcNow,
                Guid.CreateVersion7(),
                "learner@example.test",
                "Learner",
                Guid.CreateVersion7(),
                "COURSE",
                "Course")],
            3,
            7,
            50);
        var reader = new StubReader(expected);
        var useCase = new ListEnrollmentDetailsUseCase(reader);
        using var cancellation = new CancellationTokenSource();

        var actual = await useCase.ExecuteAsync(
            new ListEnrollmentDetailsQuery(3, 7),
            cancellation.Token);

        Assert.Same(expected, actual);
        Assert.Equal(3, reader.Page);
        Assert.Equal(7, reader.PageSize);
        Assert.Equal(cancellation.Token, reader.CancellationToken);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public async Task Execute_rejects_invalid_or_overflowing_pagination(int page, int pageSize)
    {
        var reader = new StubReader();
        var useCase = new ListEnrollmentDetailsUseCase(reader);

        await Assert.ThrowsAsync<EnrollmentApplicationValidationException>(() =>
            useCase.ExecuteAsync(
                new ListEnrollmentDetailsQuery(page, pageSize),
                TestContext.Current.CancellationToken));

        Assert.Equal(0, reader.CallCount);
    }

    [Fact]
    public async Task Execute_rejects_a_null_query()
    {
        var useCase = new ListEnrollmentDetailsUseCase(new StubReader());

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            useCase.ExecuteAsync(null!, TestContext.Current.CancellationToken));
    }

    private sealed class StubReader(EnrollmentDetailsPage? result = null)
        : IListEnrollmentDetailsReader
    {
        public int CallCount { get; private set; }

        public int Page { get; private set; }

        public int PageSize { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<EnrollmentDetailsPage> ReadAsync(
            int page,
            int pageSize,
            CancellationToken cancellationToken)
        {
            CallCount++;
            Page = page;
            PageSize = pageSize;
            CancellationToken = cancellationToken;
            return Task.FromResult(result ?? new EnrollmentDetailsPage([], page, pageSize, 0));
        }
    }
}
