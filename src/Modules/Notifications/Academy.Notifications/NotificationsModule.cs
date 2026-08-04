using Academy.Notifications.Contracts;
using Academy.Notifications.Data;
using Academy.Notifications.Presentation;
using Academy.Notifications.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Academy.Notifications;

public static class NotificationsModule
{
    public static IHostApplicationBuilder AddNotificationsModule(
        this IHostApplicationBuilder builder,
        IMvcBuilder mvc)
    {
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddDbContext<NotificationsDbContext>((serviceProvider, options) =>
            options.UseNpgsql(
                serviceProvider.GetRequiredService<Npgsql.NpgsqlConnection>(),
                npgsql => npgsql.MigrationsHistoryTable(
                    NotificationsDbContext.MigrationsHistoryTableName,
                    NotificationsDbContext.SchemaName)));
        builder.EnrichNpgsqlDbContext<NotificationsDbContext>(settings => settings.DisableRetry = true);
        builder.Services.AddScoped<NotificationRepository>();
        builder.Services.AddScoped<NotificationService>();
        builder.Services.AddScoped<IEnrollmentNotifications>(services =>
            services.GetRequiredService<NotificationService>());
        builder.Services.AddExceptionHandler<NotificationsExceptionHandler>();
        mvc.AddApplicationPart(typeof(NotificationsController).Assembly);
        return builder;
    }
}
