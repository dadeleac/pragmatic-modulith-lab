using Academy.Enrollments.Domain;
using Academy.Notifications.Contracts;

namespace Academy.Enrollments.Application.EnrollLearner;

public interface IEnrollLearnerPersistence
{
    Task<bool> TryAddAsync(
        Enrollment enrollment,
        EnrollmentNotificationMessage notification,
        CancellationToken cancellationToken);
}
