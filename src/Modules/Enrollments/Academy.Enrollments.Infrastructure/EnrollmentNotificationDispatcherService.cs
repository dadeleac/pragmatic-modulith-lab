using Academy.Enrollments.Application.DispatchEnrollmentNotifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Academy.Enrollments.Infrastructure;

internal sealed partial class EnrollmentNotificationDispatcherService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<EnrollmentNotificationDispatcherService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(250);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider
                    .GetRequiredService<DispatchEnrollmentNotificationsUseCase>()
                    .ExecuteAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                LogIterationFailed(logger, exception);
            }

            if (!await timer.WaitForNextTickAsync(stoppingToken))
            {
                break;
            }
        }
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Enrollment notification dispatcher iteration failed")]
    private static partial void LogIterationFailed(ILogger logger, Exception exception);
}
