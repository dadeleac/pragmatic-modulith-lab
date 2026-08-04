using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace Academy.Database;

public static class DatabaseServiceCollectionExtensions
{
    public static IHostApplicationBuilder AddAcademyDatabase(
        this IHostApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString(
            DatabaseSession.ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{DatabaseSession.ConnectionStringName}' is required.");

        builder.Services.AddNpgsqlDataSource(connectionString);
        builder.Services.AddScoped(services =>
            services.GetRequiredService<NpgsqlDataSource>().CreateConnection());
        builder.Services.AddScoped<DatabaseSession>();
        return builder;
    }
}
