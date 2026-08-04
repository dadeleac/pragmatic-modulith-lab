using Academy.Notifications.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Academy.Notifications.Data;

public sealed class NotificationRepository(NotificationsDbContext dbContext)
{
    public async Task<bool> TryAddAsync(Notification notification, CancellationToken cancellationToken)
    {
        dbContext.Notifications.Add(notification);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
        {
            dbContext.Entry(notification).State = EntityState.Detached;
            if (exception.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: NotificationsDbContext.SourceMessageUniqueIndexName
                        or NotificationsDbContext.EnrollmentUniqueIndexName
                })
            {
                return false;
            }

            throw;
        }
    }

    public Task<NotificationDto?> FindByEnrollmentAsync(
        Guid enrollmentId,
        CancellationToken cancellationToken) =>
        dbContext.Notifications
            .AsNoTracking()
            .Where(notification => notification.EnrollmentId == enrollmentId)
            .Select(notification => new NotificationDto(
                notification.Id,
                notification.SourceMessageId,
                notification.EnrollmentId,
                notification.LearnerId,
                notification.CourseId,
                notification.CreatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken);
}
