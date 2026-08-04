using Academy.Learners.Application.Directory;
using Academy.Learners.Contracts;

namespace Academy.Learners.UnitTests.Application;

public sealed class LearnerDirectoryTests
{
    [Fact]
    public async Task Exists_forwards_the_identifier_and_cancellation_token()
    {
        var learnerId = Guid.CreateVersion7();
        var persistence = new StubPersistence(wasFound: true);
        var directory = new LearnerDirectory(persistence);
        using var cancellation = new CancellationTokenSource();

        var exists = await directory.ExistsAsync(learnerId, cancellation.Token);

        Assert.True(exists);
        Assert.Equal(learnerId, persistence.LearnerId);
        Assert.Equal(cancellation.Token, persistence.CancellationToken);
    }

    private sealed class StubPersistence(bool wasFound) : ILearnerExistencePersistence
    {
        public Guid LearnerId { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Task<bool> ExistsAsync(Guid learnerId, CancellationToken cancellationToken)
        {
            LearnerId = learnerId;
            CancellationToken = cancellationToken;
            return Task.FromResult(wasFound);
        }
    }
}
