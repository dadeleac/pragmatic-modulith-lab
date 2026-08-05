namespace Academy.Enrollments.Application.ListEnrollmentDetails;

public sealed record ListEnrollmentDetailsQuery(
    int Page = ListEnrollmentDetailsQuery.DefaultPage,
    int PageSize = ListEnrollmentDetailsQuery.DefaultPageSize)
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MinimumPage = 1;
    public const int MinimumPageSize = 1;
    public const int MaximumPageSize = 100;
}
