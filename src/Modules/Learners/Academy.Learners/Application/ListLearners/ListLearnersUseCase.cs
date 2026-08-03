using Academy.Learners.Contracts;
using Academy.Learners.Domain;

namespace Academy.Learners.Application.ListLearners;

public sealed class ListLearnersUseCase(IListLearnersReader reader)
{
    public Task<LearnerPage> ExecuteAsync(
        ListLearnersQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < ListLearnersQuery.MinimumPage)
        {
            throw new LearnerValidationException("Page must be greater than or equal to 1.");
        }

        if (query.PageSize is < ListLearnersQuery.MinimumPageSize or > ListLearnersQuery.MaximumPageSize)
        {
            throw new LearnerValidationException("Page size must contain a value between 1 and 100.");
        }

        if ((long)(query.Page - 1) * query.PageSize > int.MaxValue)
        {
            throw new LearnerValidationException("The requested page is too large.");
        }

        return reader.ReadAsync(query.Page, query.PageSize, cancellationToken);
    }
}
