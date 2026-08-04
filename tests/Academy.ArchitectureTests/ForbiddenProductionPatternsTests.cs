using Academy.Courses.Domain;
using Academy.Database;
using Academy.Enrollments.Application.EnrollLearner;
using Academy.Enrollments.Contracts;
using Academy.Enrollments.Domain;
using Academy.Enrollments.Infrastructure;
using Academy.Enrollments.Presentation;
using Academy.Learners.Domain;

namespace Academy.ArchitectureTests;

public sealed class ForbiddenProductionPatternsTests
{
    [Fact]
    public void Production_assemblies_do_not_introduce_unit_of_work_generic_repositories_or_system_transactions()
    {
        var assemblies = new[]
        {
            typeof(Course).Assembly,
            typeof(DatabaseSession).Assembly,
            typeof(Learner).Assembly,
            typeof(Enrollment).Assembly,
            typeof(EnrollmentDto).Assembly,
            typeof(EnrollLearnerUseCase).Assembly,
            typeof(EnrollmentsInfrastructureServiceCollectionExtensions).Assembly,
            typeof(EnrollmentsController).Assembly
        };
        var types = assemblies.SelectMany(assembly => assembly.GetTypes()).ToArray();

        Assert.DoesNotContain(types, type => type.Name.Contains(
            "UnitOfWork",
            StringComparison.Ordinal));
        Assert.DoesNotContain(types, type => type.IsGenericTypeDefinition
            && type.Name.Contains("Repository", StringComparison.Ordinal));
        Assert.DoesNotContain(
            assemblies.SelectMany(assembly => assembly.GetReferencedAssemblies()),
            reference => string.Equals(
                reference.Name,
                "System.Transactions",
                StringComparison.Ordinal));
    }
}
