using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

const int ApiHttpPort = 5065;

var postgresPassword = builder.AddParameter("postgres-password", secret: true);
var postgres = builder.AddPostgres("postgres", password: postgresPassword);

if (!builder.Configuration.GetValue<bool>("DisablePgWeb"))
{
    postgres.WithPgWeb();
}

var academyDatabase = postgres.AddDatabase("academy");

var api = builder.AddProject<Projects.Academy_Api>("api", launchProfileName: "http")
    .WithHttpEndpoint(port: ApiHttpPort)
    .WithReference(academyDatabase)
    .WaitFor(academyDatabase)
    .WithHttpHealthCheck("/health");

var notificationPollingInterval = builder.Configuration[
    "NotificationDispatcherPollingInterval"];
if (!string.IsNullOrWhiteSpace(notificationPollingInterval))
{
    api.WithEnvironment(
        "Enrollments__NotificationDispatcher__PollingInterval",
        notificationPollingInterval);
}

var coursesMigrations = api
    .AddEFMigrations(
        "courses-migrations",
        "Academy.Courses.Infrastructure.Persistence.CoursesDbContext")
    .WithMigrationsProject("../Modules/Courses/Academy.Courses/Academy.Courses.csproj")
    .WithReference(academyDatabase)
    .WaitFor(academyDatabase)
    .RunDatabaseUpdateOnStart();

var learnersMigrations = api
    .AddEFMigrations(
        "learners-migrations",
        "Academy.Learners.Infrastructure.Persistence.LearnersDbContext")
    .WithMigrationsProject("../Modules/Learners/Academy.Learners/Academy.Learners.csproj")
    .WithReference(academyDatabase)
    .WaitFor(academyDatabase)
    .RunDatabaseUpdateOnStart();

var enrollmentsMigrations = api
    .AddEFMigrations(
        "enrollments-migrations",
        "Academy.Enrollments.Infrastructure.Persistence.EnrollmentsDbContext")
    .WithMigrationsProject("../Modules/Enrollments/Academy.Enrollments.Infrastructure/Academy.Enrollments.Infrastructure.csproj")
    .WithReference(academyDatabase)
    .WaitFor(academyDatabase)
    .RunDatabaseUpdateOnStart();

var notificationsMigrations = api
    .AddEFMigrations(
        "notifications-migrations",
        "Academy.Notifications.Data.NotificationsDbContext")
    .WithMigrationsProject("../Modules/Notifications/Academy.Notifications/Academy.Notifications.csproj")
    .WithReference(academyDatabase)
    .WaitFor(academyDatabase)
    .RunDatabaseUpdateOnStart();

api.WaitForCompletion(coursesMigrations);
api.WaitForCompletion(learnersMigrations);
api.WaitForCompletion(enrollmentsMigrations);
api.WaitForCompletion(notificationsMigrations);

builder.Build().Run();
