using Academy.Enrollments.Application;
using Academy.Enrollments.Application.GetEnrollmentById;
using Academy.Enrollments.Contracts;

namespace Academy.Enrollments.UnitTests.Application;

public sealed class GetEnrollmentByIdUseCaseTests
{
    [Fact]
    public async Task Execute_returns_the_enrollment_and_propagates_cancellation()
    {
        var enrollment = new EnrollmentDto(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            DateTimeOffset.UtcNow);
        var reader = new StubReader(enrollment);
        var useCase = new GetEnrollmentByIdUseCase(reader);
        using var cancellation = new CancellationTokenSource();

        var result = await useCase.ExecuteAsync(
            new GetEnrollmentByIdQuery(enrollment.Id),
            cancellation.Token);

        Assert.Equal(enrollment, result);
        Assert.Equal(enrollment.Id, reader.EnrollmentId);
        Assert.Equal(cancellation.Token, reader.CancellationToken);
    }

    [Fact]
    public async Task Execute_reports_a_missing_enrollment()
    {
        var useCase = new GetEnrollmentByIdUseCase(new StubReader(null));

        await Assert.ThrowsAsync<EnrollmentNotFoundException>(() =>
            useCase.ExecuteAsync(
                new GetEnrollmentByIdQuery(Guid.CreateVersion7()),
                TestContext.Current.CancellationToken));
    }

    private sealed class StubReader(EnrollmentDto? enrollment) : IGetEnrollmentByIdReader
    {
        public Guid EnrollmentId { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<EnrollmentDto?> FindAsync(
            Guid enrollmentId,
            CancellationToken cancellationToken)
        {
            EnrollmentId = enrollmentId;
            CancellationToken = cancellationToken;
            return Task.FromResult(enrollment);
        }
    }
}
