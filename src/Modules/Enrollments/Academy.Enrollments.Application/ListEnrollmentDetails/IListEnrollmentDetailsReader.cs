using Academy.Enrollments.Contracts;

namespace Academy.Enrollments.Application.ListEnrollmentDetails;

public interface IListEnrollmentDetailsReader
{
    Task<EnrollmentDetailsPage> ReadAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
