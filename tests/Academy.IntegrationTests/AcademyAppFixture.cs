using System.Security.Cryptography;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

namespace Academy.IntegrationTests;

public sealed class AcademyAppFixture : IAsyncLifetime
{
    private DistributedApplication? application;

    public HttpClient ApiClient { get; private set; } = null!;

    public string DatabaseConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var builder = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.Academy_AppHost>(
                [
                    "--DisablePgWeb=true",
                    "--NotificationDispatcherPollingInterval=00:00:00.05",
                    $"--Parameters:postgres-password={password}"
                ]);

        application = await builder.BuildAsync();

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await application.StartAsync(timeout.Token);
        await application.ResourceNotifications.WaitForResourceAsync(
            "courses-migrations",
            KnownResourceStates.Finished,
            timeout.Token);
        await application.ResourceNotifications.WaitForResourceAsync(
            "learners-migrations",
            KnownResourceStates.Finished,
            timeout.Token);
        await application.ResourceNotifications.WaitForResourceAsync(
            "enrollments-migrations",
            KnownResourceStates.Finished,
            timeout.Token);
        await application.ResourceNotifications.WaitForResourceAsync(
            "notifications-migrations",
            KnownResourceStates.Finished,
            timeout.Token);
        await application.ResourceNotifications.WaitForResourceHealthyAsync(
            "api",
            timeout.Token);

        ApiClient = application.CreateHttpClient("api");
        DatabaseConnectionString = await application.GetConnectionStringAsync(
            "academy",
            timeout.Token)
            ?? throw new InvalidOperationException("The academy connection string was not published.");
    }

    public async ValueTask DisposeAsync()
    {
        ApiClient?.Dispose();

        if (application is not null)
        {
            await application.DisposeAsync();
        }
    }
}

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class AcademyAppCollection : ICollectionFixture<AcademyAppFixture>
{
    public const string Name = "Academy application";
}
