using Academy.Database;
using Academy.Enrollments.Application;
using Academy.Enrollments.Application.DispatchEnrollmentNotifications;
using Academy.Enrollments.Application.EnrollLearner;
using Academy.Enrollments.Application.GetEnrollmentById;
using Academy.Enrollments.Domain;
using Academy.Notifications.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Academy.Enrollments.Infrastructure.Persistence;

internal sealed class EfEnrollmentsPersistence(
    EnrollmentsDbContext dbContext,
    DatabaseSession databaseSession) :
    IEnrollLearnerPersistence,
    IGetEnrollmentByIdReader,
    IEnrollmentNotificationOutbox
{
    public async Task<bool> TryAddAsync(
        Enrollment enrollment,
        EnrollmentNotificationMessage notification,
        CancellationToken cancellationToken)
    {
        await databaseSession.EnlistAsync(dbContext, cancellationToken);
        dbContext.Enrollments.Add(enrollment);
        var outboxMessage = new EnrollmentNotificationOutboxMessage(
            notification.MessageId,
            notification.EnrollmentId,
            notification.LearnerId,
            notification.CourseId,
            notification.EnrolledAtUtc);
        dbContext.EnrollmentNotificationOutbox.Add(outboxMessage);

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
                    or EnrollmentsDbContext.OutboxEnrollmentUniqueConstraintName
            })
        {
            dbContext.Entry(enrollment).State = EntityState.Detached;
            dbContext.Entry(outboxMessage).State = EntityState.Detached;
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

    public async Task<IReadOnlyList<PendingEnrollmentNotification>> GetPendingAsync(
        int batchSize,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken) =>
        await dbContext.EnrollmentNotificationOutbox
            .AsNoTracking()
            .Where(message => message.ProcessedAtUtc == null && message.NextAttemptAtUtc <= nowUtc)
            .OrderBy(message => message.NextAttemptAtUtc)
            .ThenBy(message => message.MessageId)
            .Take(batchSize)
            .Select(message => new PendingEnrollmentNotification(
                new EnrollmentNotificationMessage(
                    message.MessageId,
                    message.EnrollmentId,
                    message.LearnerId,
                    message.CourseId,
                    message.EnrolledAtUtc),
                message.AttemptCount))
            .ToListAsync(cancellationToken);

    public async Task MarkProcessedAsync(
        Guid messageId,
        DateTimeOffset processedAtUtc,
        CancellationToken cancellationToken)
    {
        var message = await dbContext.EnrollmentNotificationOutbox.SingleAsync(
            item => item.MessageId == messageId,
            cancellationToken);
        message.MarkProcessed(processedAtUtc);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkFailedAsync(
        Guid messageId,
        int attemptCount,
        DateTimeOffset nextAttemptAtUtc,
        string errorType,
        CancellationToken cancellationToken)
    {
        var message = await dbContext.EnrollmentNotificationOutbox.SingleAsync(
            item => item.MessageId == messageId,
            cancellationToken);
        message.MarkFailed(attemptCount, nextAttemptAtUtc, errorType);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
