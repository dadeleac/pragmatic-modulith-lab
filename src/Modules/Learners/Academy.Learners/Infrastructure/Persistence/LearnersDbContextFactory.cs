using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Academy.Learners.Infrastructure.Persistence;

internal sealed class LearnersDbContextFactory : IDesignTimeDbContextFactory<LearnersDbContext>
{
    public LearnersDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(
                $"ConnectionStrings__{LearnersDbContext.ConnectionStringName}")
            ?? Environment.GetEnvironmentVariable("ACADEMY_DESIGNTIME_CONNECTION")
            ?? "Host=localhost;Database=academy;Username=postgres";

        var options = new DbContextOptionsBuilder<LearnersDbContext>()
            .UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable(
                    LearnersDbContext.MigrationsHistoryTableName,
                    LearnersDbContext.SchemaName))
            .Options;

        return new LearnersDbContext(options);
    }
}
