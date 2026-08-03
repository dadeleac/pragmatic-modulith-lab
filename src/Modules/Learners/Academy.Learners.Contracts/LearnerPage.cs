namespace Academy.Learners.Contracts;

public sealed record LearnerPage(
    IReadOnlyList<LearnerDto> Items,
    int Page,
    int PageSize,
    long TotalCount);
