namespace Academy.Enrollments.Application.ListEnrollmentDetails;

public sealed record ListEnrollmentDetailsQuery
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaximumPageSize = 100;

    public ListEnrollmentDetailsQuery(
        int page = DefaultPage,
        int pageSize = DefaultPageSize)
    {
        Page = page;
        PageSize = pageSize;
    }

    public int Page { get; }

    public int PageSize { get; }
}
