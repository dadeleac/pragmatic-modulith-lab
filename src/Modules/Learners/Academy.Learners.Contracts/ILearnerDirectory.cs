namespace Academy.Learners.Contracts;

public interface ILearnerDirectory
{
    Task<bool> ExistsAsync(
        Guid learnerId,
        CancellationToken cancellationToken);
}
