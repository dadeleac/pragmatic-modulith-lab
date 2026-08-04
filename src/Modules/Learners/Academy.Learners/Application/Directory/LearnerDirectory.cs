using Academy.Learners.Contracts;

namespace Academy.Learners.Application.Directory;

public sealed class LearnerDirectory(
    ILearnerExistencePersistence persistence) : ILearnerDirectory
{
    public Task<bool> ExistsAsync(
        Guid learnerId,
        CancellationToken cancellationToken) =>
        persistence.ExistsAsync(learnerId, cancellationToken);
}
