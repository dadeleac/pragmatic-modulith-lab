using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Academy.Enrollments.Infrastructure.Persistence;

internal sealed class EnrollmentsDbContextFactory : IDesignTimeDbContextFactory<EnrollmentsDbContext>
{
    public EnrollmentsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(
                $"ConnectionStrings__{EnrollmentsDbContext.ConnectionStringName}")
            ?? Environment.GetEnvironmentVariable("ACADEMY_DESIGNTIME_CONNECTION")
            ?? "Host=localhost;Database=academy;Username=postgres";

        var options = new DbContextOptionsBuilder<EnrollmentsDbContext>()
            .UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable(
                    EnrollmentsDbContext.MigrationsHistoryTableName,
                    EnrollmentsDbContext.SchemaName))
            .Options;

        return new EnrollmentsDbContext(options);
    }
}
