using Academy.Enrollments.Contracts;

namespace Academy.Enrollments.Application.GetEnrollmentById;

public sealed class GetEnrollmentByIdUseCase(
    IGetEnrollmentByIdReader reader)
{
    public async Task<EnrollmentDto> ExecuteAsync(
        GetEnrollmentByIdQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.EnrollmentId == Guid.Empty)
        {
            throw new EnrollmentNotFoundException(query.EnrollmentId);
        }

        return await reader.FindAsync(query.EnrollmentId, cancellationToken)
            ?? throw new EnrollmentNotFoundException(query.EnrollmentId);
    }
}
