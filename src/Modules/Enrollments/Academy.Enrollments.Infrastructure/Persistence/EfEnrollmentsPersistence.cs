using Academy.Database;
using Academy.Enrollments.Application;
using Academy.Enrollments.Application.EnrollLearner;
using Academy.Enrollments.Application.GetEnrollmentById;
using Academy.Enrollments.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Academy.Enrollments.Infrastructure.Persistence;

internal sealed class EfEnrollmentsPersistence(
    EnrollmentsDbContext dbContext,
    DatabaseSession databaseSession) :
    IEnrollLearnerPersistence,
    IGetEnrollmentByIdReader
{
    public async Task<bool> TryAddAsync(
        Enrollment enrollment,
        CancellationToken cancellationToken)
    {
        await databaseSession.EnlistAsync(dbContext, cancellationToken);
        dbContext.Enrollments.Add(enrollment);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: EnrollmentsDbContext.LearnerCourseUniqueIndexName
            })
        {
            dbContext.Entry(enrollment).State = EntityState.Detached;
            return false;
        }
    }

    public Task<Academy.Enrollments.Contracts.EnrollmentDto?> FindAsync(
        Guid enrollmentId,
        CancellationToken cancellationToken)
    {
        return dbContext.Enrollments
            .AsNoTracking()
            .Where(enrollment => enrollment.Id == enrollmentId)
            .Select(enrollment => new Academy.Enrollments.Contracts.EnrollmentDto(
                enrollment.Id,
                enrollment.LearnerId,
                enrollment.CourseId,
                enrollment.EnrolledAtUtc))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
