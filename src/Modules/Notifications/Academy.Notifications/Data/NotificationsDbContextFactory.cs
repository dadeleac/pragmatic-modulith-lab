using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Academy.Notifications.Data;

internal sealed class NotificationsDbContextFactory : IDesignTimeDbContextFactory<NotificationsDbContext>
{
    public NotificationsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(
                $"ConnectionStrings__{NotificationsDbContext.ConnectionStringName}")
            ?? Environment.GetEnvironmentVariable("ACADEMY_DESIGNTIME_CONNECTION")
            ?? "Host=localhost;Database=academy;Username=postgres";
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(
                NotificationsDbContext.MigrationsHistoryTableName,
                NotificationsDbContext.SchemaName))
            .Options;
        return new NotificationsDbContext(options);
    }
}
