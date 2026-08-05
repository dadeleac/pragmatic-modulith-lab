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
        var joinedQuery =
            from enrollment in dbContext.Enrollments
            join learner in dbContext.Learners on enrollment.LearnerId equals learner.Id
            join course in dbContext.Courses on enrollment.CourseId equals course.Id
            select new
            {
                enrollment.Id,
                enrollment.EnrolledAtUtc,
                enrollment.LearnerId,
                LearnerEmail = learner.Email,
                LearnerName = learner.Name,
                enrollment.CourseId,
                CourseCode = course.Code,
                CourseTitle = course.Title
            };

        var totalCount = await joinedQuery.LongCountAsync(cancellationToken);
        var offset = checked((page - 1) * pageSize);
        var items = await joinedQuery
            .OrderByDescending(details => details.EnrolledAtUtc)
            .ThenByDescending(details => details.Id)
            .Skip(offset)
            .Take(pageSize)
            .Select(details => new EnrollmentDetailsDto(
                details.Id,
                details.EnrolledAtUtc,
                details.LearnerId,
                details.LearnerEmail,
                details.LearnerName,
                details.CourseId,
                details.CourseCode,
                details.CourseTitle))
            .ToListAsync(cancellationToken);

        return new EnrollmentDetailsPage(items, page, pageSize, totalCount);
    }
}
