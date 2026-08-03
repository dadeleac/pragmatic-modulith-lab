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

var coursesMigrations = api
    .AddEFMigrations(
        "courses-migrations",
        "Academy.Courses.Infrastructure.Persistence.CoursesDbContext")
    .WithMigrationsProject("../Modules/Courses/Academy.Courses/Academy.Courses.csproj")
    .WithReference(academyDatabase)
    .WaitFor(academyDatabase)
    .RunDatabaseUpdateOnStart();

api.WaitForCompletion(coursesMigrations);

builder.Build().Run();
