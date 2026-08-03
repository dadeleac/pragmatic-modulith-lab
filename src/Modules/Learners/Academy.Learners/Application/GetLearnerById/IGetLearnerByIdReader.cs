using Academy.Learners.Contracts;

namespace Academy.Learners.Application.GetLearnerById;

public interface IGetLearnerByIdReader
{
    Task<LearnerDto?> FindAsync(Guid learnerId, CancellationToken cancellationToken);
}
