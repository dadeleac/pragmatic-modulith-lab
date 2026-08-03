namespace Academy.Learners.Application.ListLearners;

public sealed record ListLearnersQuery(
    int Page = ListLearnersQuery.DefaultPage,
    int PageSize = ListLearnersQuery.DefaultPageSize)
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MinimumPage = 1;
    public const int MinimumPageSize = 1;
    public const int MaximumPageSize = 100;
}
