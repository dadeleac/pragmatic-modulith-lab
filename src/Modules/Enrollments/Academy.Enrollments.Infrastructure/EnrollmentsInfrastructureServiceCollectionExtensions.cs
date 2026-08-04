using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Academy.Enrollments.Infrastructure;

public static class EnrollmentsInfrastructureServiceCollectionExtensions
{
    public static IHostApplicationBuilder AddEnrollmentsInfrastructure(
        this IHostApplicationBuilder builder)
    {
        const string pollingIntervalKey =
            "Enrollments:NotificationDispatcher:PollingInterval";
        var configuredPollingInterval = builder.Configuration[pollingIntervalKey];
        var pollingInterval = string.IsNullOrWhiteSpace(configuredPollingInterval)
            ? TimeSpan.FromSeconds(5)
            : TimeSpan.Parse(configuredPollingInterval, CultureInfo.InvariantCulture);
        if (pollingInterval <= TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                $"Configuration '{pollingIntervalKey}' must be greater than zero.");
        }

        builder.Services.AddSingleton(
            new EnrollmentNotificationDispatcherOptions(pollingInterval));
        builder.Services.AddDbContext<Persistence.EnrollmentsDbContext>((serviceProvider, options) =>
            options.UseNpgsql(
                serviceProvider.GetRequiredService<Npgsql.NpgsqlConnection>(),
                npgsql => npgsql.MigrationsHistoryTable(
                    Persistence.EnrollmentsDbContext.MigrationsHistoryTableName,
                    Persistence.EnrollmentsDbContext.SchemaName)));
        builder.EnrichNpgsqlDbContext<Persistence.EnrollmentsDbContext>(settings =>
            settings.DisableRetry = true);
        builder.Services.AddDbContext<Persistence.ReadModels.EnrollmentReadDbContext>(
            (serviceProvider, options) => options.UseNpgsql(
                serviceProvider.GetRequiredService<Npgsql.NpgsqlDataSource>()));
        builder.EnrichNpgsqlDbContext<Persistence.ReadModels.EnrollmentReadDbContext>(settings =>
            settings.DisableRetry = true);

        builder.Services.AddScoped<Persistence.EfEnrollmentsPersistence>();
        builder.Services.AddScoped<Application.EnrollLearner.IEnrollLearnerPersistence>(serviceProvider =>
            serviceProvider.GetRequiredService<Persistence.EfEnrollmentsPersistence>());
        builder.Services.AddScoped<Application.GetEnrollmentById.IGetEnrollmentByIdReader>(serviceProvider =>
            serviceProvider.GetRequiredService<Persistence.EfEnrollmentsPersistence>());
        builder.Services.AddScoped<Application.ListEnrollmentDetails.IListEnrollmentDetailsReader,
            Persistence.ReadModels.EfEnrollmentDetailsReader>();
        builder.Services.AddScoped<Application.DispatchEnrollmentNotifications.IEnrollmentNotificationOutbox>(serviceProvider =>
            serviceProvider.GetRequiredService<Persistence.EfEnrollmentsPersistence>());
        builder.Services.AddScoped<Application.IEnrollmentTransactionRunner, EnrollmentTransactionRunner>();
        builder.Services.AddHostedService<EnrollmentNotificationDispatcherService>();
        return builder;
    }
}
