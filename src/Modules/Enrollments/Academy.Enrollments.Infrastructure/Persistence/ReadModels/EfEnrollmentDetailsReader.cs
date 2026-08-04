using Academy.Enrollments.Application.ListEnrollmentDetails;
using Academy.Enrollments.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Academy.Enrollments.Infrastructure.Persistence.ReadModels;

internal sealed class EfEnrollmentDetailsReader(
    EnrollmentReadDbContext dbContext) : IListEnrollmentDetailsReader
{
    public async Task<EnrollmentDetailsPage> ReadAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var totalCount = await dbContext.Enrollments.LongCountAsync(cancellationToken);
        var offset = checked((page - 1) * pageSize);

        var items = await (
            from enrollment in dbContext.Enrollments
            join learner in dbContext.Learners on enrollment.LearnerId equals learner.Id
            join course in dbContext.Courses on enrollment.CourseId equals course.Id
            orderby enrollment.EnrolledAtUtc descending, enrollment.Id descending
            select new EnrollmentDetailsDto(
                enrollment.Id,
                enrollment.EnrolledAtUtc,
                enrollment.LearnerId,
                learner.Email,
                learner.Name,
                enrollment.CourseId,
                course.Code,
                course.Title))
            .Skip(offset)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new EnrollmentDetailsPage(items, page, pageSize, totalCount);
    }
}
