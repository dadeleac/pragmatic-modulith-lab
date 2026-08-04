using System.Reflection;
using System.Xml.Linq;
using Academy.Enrollments.Application;
using Academy.Enrollments.Application.DispatchEnrollmentNotifications;
using Academy.Enrollments.Application.EnrollLearner;
using Academy.Enrollments.Application.GetEnrollmentById;
using Academy.Enrollments.Application.ListEnrollmentDetails;
using Academy.Enrollments.Contracts;
using Academy.Enrollments.Domain;
using Academy.Enrollments.Infrastructure;
using Academy.Enrollments.Presentation;

namespace Academy.ArchitectureTests;

public sealed class EnrollmentsArchitectureTests
{
    private static readonly string[] EfReadModelTypeNames =
    [
        "EnrollmentReadDbContext",
        "EnrollmentReadModel",
        "LearnerReadModel",
        "CourseReadModel",
        "EfEnrollmentDetailsReader"
    ];

    [Fact]
    public void Physical_layer_projects_have_only_the_allowed_references()
    {
        AssertProjectReferences(
            "src/Modules/Enrollments/Academy.Enrollments.Contracts/Academy.Enrollments.Contracts.csproj");
        AssertProjectReferences(
            "src/Modules/Enrollments/Academy.Enrollments.Domain/Academy.Enrollments.Domain.csproj");
        AssertProjectReferences(
            "src/Modules/Enrollments/Academy.Enrollments.Application/Academy.Enrollments.Application.csproj",
            "Academy.Enrollments.Contracts",
            "Academy.Enrollments.Domain",
            "Academy.Courses.Contracts",
            "Academy.Learners.Contracts",
            "Academy.Notifications.Contracts");
        AssertProjectReferences(
            "src/Modules/Enrollments/Academy.Enrollments.Infrastructure/Academy.Enrollments.Infrastructure.csproj",
            "Academy.Enrollments.Application",
            "Academy.Enrollments.Contracts",
            "Academy.Enrollments.Domain",
            "Academy.Database");
        AssertProjectReferences(
            "src/Modules/Enrollments/Academy.Enrollments.Presentation/Academy.Enrollments.Presentation.csproj",
            "Academy.Enrollments.Application",
            "Academy.Enrollments.Contracts");
        AssertProjectReferences(
            "src/Modules/Enrollments/Academy.Enrollments/Academy.Enrollments.csproj",
            "Academy.Enrollments.Application",
            "Academy.Enrollments.Infrastructure",
            "Academy.Enrollments.Presentation");
    }

    [Fact]
    public void Shared_database_does_not_reference_business_modules()
    {
        AssertProjectReferences("src/Academy.Database/Academy.Database.csproj");
    }

    [Fact]
    public void Enrollments_use_cases_and_ports_are_owned_by_application_and_implemented_by_infrastructure()
    {
        var applicationAssembly = typeof(EnrollLearnerUseCase).Assembly;
        var infrastructureTypes = typeof(EnrollmentsInfrastructureServiceCollectionExtensions)
            .Assembly
            .GetTypes()
            .Where(type => type.Namespace?.StartsWith(
                "Academy.Enrollments.Infrastructure",
                StringComparison.Ordinal) == true)
            .ToArray();
        var ports = new[]
        {
            typeof(IEnrollLearnerPersistence),
            typeof(IGetEnrollmentByIdReader),
            typeof(IEnrollmentTransactionRunner),
            typeof(IEnrollmentNotificationOutbox),
            typeof(IListEnrollmentDetailsReader)
        };

        var useCases = applicationAssembly.GetTypes()
            .Where(type => type.Name.EndsWith("UseCase", StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(useCases);
        Assert.All(useCases, type => Assert.StartsWith(
            "Academy.Enrollments.Application.",
            type.Namespace));
        Assert.All(ports, port =>
        {
            Assert.True(
                string.Equals(
                    port.Namespace,
                    "Academy.Enrollments.Application",
                    StringComparison.Ordinal)
                || port.Namespace?.StartsWith(
                    "Academy.Enrollments.Application.",
                    StringComparison.Ordinal) == true);
            Assert.Contains(infrastructureTypes, port.IsAssignableFrom);
        });
    }

    [Fact]
    public void Enrollment_details_reader_has_one_production_implementation_in_infrastructure()
    {
        var implementations = typeof(EnrollmentsInfrastructureServiceCollectionExtensions)
            .Assembly
            .GetTypes()
            .Where(type => typeof(IListEnrollmentDetailsReader).IsAssignableFrom(type))
            .Where(type => type is { IsInterface: false, IsAbstract: false })
            .ToArray();

        var implementation = Assert.Single(implementations);
        Assert.StartsWith("Academy.Enrollments.Infrastructure.", implementation.Namespace);
        Assert.Same(typeof(ListEnrollmentDetailsUseCase).Assembly, typeof(IListEnrollmentDetailsReader).Assembly);
        Assert.DoesNotContain(
            typeof(ListEnrollmentDetailsUseCase).Assembly.GetReferencedAssemblies(),
            reference => reference.Name is "Microsoft.EntityFrameworkCore" or "Dapper" or "Npgsql");
        Assert.DoesNotContain(
            typeof(EnrollmentDetailsPage).Assembly.GetReferencedAssemblies(),
            reference => reference.Name is "Microsoft.EntityFrameworkCore" or "Dapper" or "Npgsql");
    }

    [Fact]
    public void Ef_read_model_is_internal_non_owning_and_has_no_tooling_factory_or_migrations()
    {
        var infrastructureAssembly = typeof(EnrollmentsInfrastructureServiceCollectionExtensions).Assembly;
        var readModelTypes = EfReadModelTypeNames
            .Select(name => infrastructureAssembly.GetType(
                $"Academy.Enrollments.Infrastructure.Persistence.ReadModels.{name}"))
            .ToArray();

        Assert.DoesNotContain(readModelTypes, type => type is null);
        Assert.All(readModelTypes, type => Assert.False(type!.IsPublic));
        Assert.DoesNotContain(
            readModelTypes,
            type => type!.Name.EndsWith("Factory", StringComparison.Ordinal));

        var migrationDirectory = PathFromRepository(
            "src/Modules/Enrollments/Academy.Enrollments.Infrastructure/Persistence/Migrations");
        Assert.DoesNotContain(
            Directory.EnumerateFiles(migrationDirectory, "*.cs"),
            file => File.ReadAllText(file).Contains(
                "EnrollmentReadDbContext",
                StringComparison.Ordinal));
    }

    [Fact]
    public void Enrollments_core_and_presentation_do_not_reference_the_shared_database()
    {
        AssertDoesNotReferenceDatabase(typeof(Enrollment).Assembly);
        AssertDoesNotReferenceDatabase(typeof(EnrollmentDto).Assembly);
        AssertDoesNotReferenceDatabase(typeof(EnrollLearnerUseCase).Assembly);
        AssertDoesNotReferenceDatabase(typeof(EnrollmentsController).Assembly);
    }

    [Fact]
    public void Api_references_enrollments_only_through_bootstrap_and_database_composition()
    {
        AssertProjectReferences(
            "src/Academy.Api/Academy.Api.csproj",
            "Academy.ServiceDefaults",
            "Academy.Database",
            "Academy.Courses",
            "Academy.Learners",
            "Academy.Enrollments",
            "Academy.Notifications");
    }

    private static void AssertProjectReferences(
        string projectPath,
        params string[] expectedProjectNames)
    {
        var project = XDocument.Load(PathFromRepository(projectPath));
        var actual = project
            .Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension(
                (string?)reference.Attribute("Include") ?? string.Empty))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            expectedProjectNames.OrderBy(name => name, StringComparer.Ordinal),
            actual);
    }

    private static void AssertDoesNotReferenceDatabase(Assembly assembly) =>
        Assert.DoesNotContain(
            assembly.GetReferencedAssemblies(),
            reference => string.Equals(
                reference.Name,
                "Academy.Database",
                StringComparison.Ordinal));

    private static string PathFromRepository(string relativePath) =>
        Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "../../../../..",
            relativePath));
}
