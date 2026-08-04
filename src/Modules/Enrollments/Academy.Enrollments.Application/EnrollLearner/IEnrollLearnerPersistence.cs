using Academy.Enrollments.Domain;

namespace Academy.Enrollments.Application.EnrollLearner;

public interface IEnrollLearnerPersistence
{
    Task<bool> TryAddAsync(
        Enrollment enrollment,
        CancellationToken cancellationToken);
}
