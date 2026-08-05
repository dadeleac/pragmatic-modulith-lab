namespace Academy.Enrollments.Contracts;

public sealed record EnrollmentDetailsPage(
    IReadOnlyList<EnrollmentDetailsDto> Items,
    int Page,
    int PageSize,
    long TotalCount);
