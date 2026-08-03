using Academy.Learners.Contracts;

namespace Academy.Learners.Application.GetLearnerById;

public sealed class GetLearnerByIdUseCase(IGetLearnerByIdReader reader)
{
    public async Task<LearnerDto> ExecuteAsync(
        GetLearnerByIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return await reader.FindAsync(query.LearnerId, cancellationToken)
            ?? throw new LearnerNotFoundException(query.LearnerId);
    }
}
