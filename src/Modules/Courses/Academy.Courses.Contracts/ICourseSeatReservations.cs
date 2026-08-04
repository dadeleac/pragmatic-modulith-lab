namespace Academy.Courses.Contracts;

public interface ICourseSeatReservations
{
    Task<ReserveCourseSeatOutcome> ReserveAsync(
        Guid courseId,
        CancellationToken cancellationToken);
}
