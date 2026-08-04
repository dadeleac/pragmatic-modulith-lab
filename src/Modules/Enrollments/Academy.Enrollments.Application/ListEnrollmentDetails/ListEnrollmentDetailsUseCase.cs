using Academy.Enrollments.Contracts;

namespace Academy.Enrollments.Application.ListEnrollmentDetails;

public sealed class ListEnrollmentDetailsUseCase(
    IListEnrollmentDetailsReader reader)
{
    public Task<EnrollmentDetailsPage> ExecuteAsync(
        ListEnrollmentDetailsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < ListEnrollmentDetailsQuery.MinimumPage)
        {
            throw new EnrollmentApplicationValidationException(
                $"Page must be at least {ListEnrollmentDetailsQuery.MinimumPage}.");
        }

        if (query.PageSize is < ListEnrollmentDetailsQuery.MinimumPageSize
            or > ListEnrollmentDetailsQuery.MaximumPageSize)
        {
            throw new EnrollmentApplicationValidationException(
                $"Page size must be between {ListEnrollmentDetailsQuery.MinimumPageSize} "
                + $"and {ListEnrollmentDetailsQuery.MaximumPageSize}.");
        }

        try
        {
            _ = checked((query.Page - ListEnrollmentDetailsQuery.MinimumPage) * query.PageSize);
        }
        catch (OverflowException exception)
        {
            throw new EnrollmentApplicationValidationException(
                "The requested page exceeds the supported pagination range.",
                exception);
        }

        return reader.ReadAsync(query.Page, query.PageSize, cancellationToken);
    }
}
