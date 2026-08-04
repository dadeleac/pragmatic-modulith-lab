using Academy.Courses.Contracts;

namespace Academy.Courses.Application.ReserveCourseSeat;

public interface IReserveCourseSeatPersistence
{
    Task<ReserveCourseSeatOutcome> ReserveAsync(
        Guid courseId,
        CancellationToken cancellationToken);
}
