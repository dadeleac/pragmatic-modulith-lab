using Academy.Learners.Contracts;

namespace Academy.Learners.Application.ListLearners;

public interface IListLearnersReader
{
    Task<LearnerPage> ReadAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
