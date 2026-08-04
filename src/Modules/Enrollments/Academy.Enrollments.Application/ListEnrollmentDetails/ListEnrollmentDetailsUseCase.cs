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

        if (query.Page < 1)
        {
            throw new EnrollmentApplicationValidationException("Page must be at least 1.");
        }

        if (query.PageSize is < 1 or > ListEnrollmentDetailsQuery.MaximumPageSize)
        {
            throw new EnrollmentApplicationValidationException(
                $"Page size must be between 1 and {ListEnrollmentDetailsQuery.MaximumPageSize}.");
        }

        try
        {
            _ = checked((query.Page - 1) * query.PageSize);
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
