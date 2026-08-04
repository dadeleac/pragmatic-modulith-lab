using Academy.Courses.Contracts;

namespace Academy.Courses.Application.ReserveCourseSeat;

public sealed class ReserveCourseSeatUseCase(
    IReserveCourseSeatPersistence persistence) : ICourseSeatReservations
{
    public Task<ReserveCourseSeatOutcome> ReserveAsync(
        Guid courseId,
        CancellationToken cancellationToken) =>
        persistence.ReserveAsync(courseId, cancellationToken);
}
