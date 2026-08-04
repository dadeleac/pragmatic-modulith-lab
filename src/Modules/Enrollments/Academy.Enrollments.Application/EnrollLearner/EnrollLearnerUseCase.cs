using Academy.Courses.Contracts;
using Academy.Enrollments.Contracts;
using Academy.Enrollments.Domain;
using Academy.Learners.Contracts;
using Academy.Notifications.Contracts;

namespace Academy.Enrollments.Application.EnrollLearner;

public sealed class EnrollLearnerUseCase(
    ILearnerDirectory learnerDirectory,
    ICourseSeatReservations courseSeatReservations,
    IEnrollLearnerPersistence persistence,
    IEnrollmentTransactionRunner transactionRunner,
    TimeProvider timeProvider)
{
    public async Task<EnrollmentDto> ExecuteAsync(
        EnrollLearnerCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var now = timeProvider.GetUtcNow();
        Enrollment enrollment;
        try
        {
            enrollment = Enrollment.Create(
                Guid.CreateVersion7(now),
                command.LearnerId,
                command.CourseId,
                now);
        }
        catch (EnrollmentValidationException exception)
        {
            throw new EnrollmentApplicationValidationException(exception.Message);
        }

        return await transactionRunner.ExecuteAsync(
            async transactionCancellationToken =>
            {
                if (!await learnerDirectory.ExistsAsync(
                        enrollment.LearnerId,
                        transactionCancellationToken))
                {
                    throw new EnrollmentLearnerNotFoundException(enrollment.LearnerId);
                }

                var reservation = await courseSeatReservations.ReserveAsync(
                    enrollment.CourseId,
                    transactionCancellationToken);

                switch (reservation)
                {
                    case ReserveCourseSeatOutcome.Reserved:
                        break;
                    case ReserveCourseSeatOutcome.CourseNotFound:
                        throw new EnrollmentCourseNotFoundException(enrollment.CourseId);
                    case ReserveCourseSeatOutcome.CourseFull:
                        throw new EnrollmentCourseFullException(enrollment.CourseId);
                    default:
                        throw new InvalidOperationException(
                            $"Unsupported course seat reservation outcome: {reservation}.");
                }

                var notification = new EnrollmentNotificationMessage(
                    Guid.CreateVersion7(enrollment.EnrolledAtUtc),
                    enrollment.Id,
                    enrollment.LearnerId,
                    enrollment.CourseId,
                    enrollment.EnrolledAtUtc);

                if (!await persistence.TryAddAsync(
                        enrollment,
                        notification,
                        transactionCancellationToken))
                {
                    throw new DuplicateEnrollmentException(
                        enrollment.LearnerId,
                        enrollment.CourseId);
                }

                return new EnrollmentDto(
                    enrollment.Id,
                    enrollment.LearnerId,
                    enrollment.CourseId,
                    enrollment.EnrolledAtUtc);
            },
            cancellationToken);
    }
}
