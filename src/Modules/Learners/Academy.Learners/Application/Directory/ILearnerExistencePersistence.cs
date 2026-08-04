namespace Academy.Learners.Application.Directory;

public interface ILearnerExistencePersistence
{
    Task<bool> ExistsAsync(
        Guid learnerId,
        CancellationToken cancellationToken);
}
