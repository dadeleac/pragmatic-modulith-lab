using Academy.Enrollments.Contracts;

namespace Academy.Enrollments.Application.GetEnrollmentById;

public interface IGetEnrollmentByIdReader
{
    Task<EnrollmentDto?> FindAsync(
        Guid enrollmentId,
        CancellationToken cancellationToken);
}
