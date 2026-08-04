using Academy.Courses;
using Academy.Database;
using Academy.Enrollments;
using Academy.Learners;
using Academy.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Academy.IntegrationTests;

public sealed class DatabaseObservabilityTests
{
    [Fact]
    public async Task Every_context_contributes_a_health_check_that_detects_an_unreachable_database()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:academy"] =
                "Host=127.0.0.1;Port=1;Database=academy;Username=academy;Password=academy;Timeout=1"
        });

        var mvc = builder.Services.AddControllers();
        builder.AddAcademyDatabase();
        builder.AddCoursesModule(mvc);
        builder.AddLearnersModule(mvc);
        builder.AddEnrollmentsModule(mvc);
        builder.AddNotificationsModule(mvc);

        using var host = builder.Build();
        var expectedChecks = new[]
        {
            "CoursesDbContext",
            "LearnersDbContext",
            "EnrollmentsDbContext",
            "NotificationsDbContext"
        };
        var registrations = host.Services
            .GetRequiredService<IOptions<HealthCheckServiceOptions>>()
            .Value
            .Registrations;

        foreach (var expectedCheck in expectedChecks)
        {
            Assert.Contains(registrations, registration =>
                string.Equals(registration.Name, expectedCheck, StringComparison.Ordinal));
        }

        var health = await host.Services
            .GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(
                registration => expectedChecks.Contains(registration.Name, StringComparer.Ordinal),
                TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Unhealthy, health.Status);
    }
}
