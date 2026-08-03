using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Academy.Courses.Infrastructure.Persistence;

internal sealed class CoursesDbContextFactory : IDesignTimeDbContextFactory<CoursesDbContext>
{
    public CoursesDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(
                $"ConnectionStrings__{CoursesDbContext.ConnectionStringName}")
            ?? Environment.GetEnvironmentVariable("ACADEMY_DESIGNTIME_CONNECTION")
            ?? "Host=localhost;Database=academy;Username=postgres";

        var options = new DbContextOptionsBuilder<CoursesDbContext>()
            .UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable(
                    CoursesDbContext.MigrationsHistoryTableName,
                    CoursesDbContext.SchemaName))
            .Options;

        return new CoursesDbContext(options);
    }
}
