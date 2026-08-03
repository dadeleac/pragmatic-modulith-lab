using Academy.Learners.Application.RegisterLearner;
using Academy.Learners.Domain;

namespace Academy.Learners.UnitTests.Application;

public sealed class RegisterLearnerUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 3, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Execute_registers_and_persists_a_learner()
    {
        var persistence = new StubRegisterLearnerPersistence(wasAdded: true);
        var useCase = new RegisterLearnerUseCase(persistence, new StubTimeProvider(Now));
        using var cancellation = new CancellationTokenSource();

        var result = await useCase.ExecuteAsync(
            new RegisterLearnerCommand("Ada@Example.com", "Ada Lovelace"),
            cancellation.Token);

        Assert.Equal(7, result.Id.Version);
        Assert.Equal("ada@example.com", result.Email);
        Assert.Equal("Ada Lovelace", result.Name);
        Assert.Equal(Now, result.RegisteredAtUtc);
        Assert.NotNull(persistence.Learner);
        Assert.Equal(result.Id, persistence.Learner.Id);
        Assert.Equal(cancellation.Token, persistence.CancellationToken);
    }

    [Fact]
    public async Task Execute_reports_an_email_conflict()
    {
        var persistence = new StubRegisterLearnerPersistence(wasAdded: false);
        var useCase = new RegisterLearnerUseCase(persistence, new StubTimeProvider(Now));

        var exception = await Assert.ThrowsAsync<LearnerEmailConflictException>(() =>
            useCase.ExecuteAsync(
                new RegisterLearnerCommand("Ada@Example.com", "Ada Lovelace"),
                TestContext.Current.CancellationToken));

        Assert.Contains("ada@example.com", exception.Message, StringComparison.Ordinal);
    }

    private sealed class StubRegisterLearnerPersistence(bool wasAdded)
        : IRegisterLearnerPersistence
    {
        public Learner? Learner { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<bool> TryAddAsync(
            Learner learner,
            CancellationToken cancellationToken)
        {
            Learner = learner;
            CancellationToken = cancellationToken;
            return Task.FromResult(wasAdded);
        }
    }

    private sealed class StubTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
