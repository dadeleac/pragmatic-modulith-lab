using System.Xml.Linq;
using Academy.Notifications;
using Academy.Notifications.Contracts;
using Academy.Notifications.Data;
using Academy.Notifications.Presentation;
using Academy.Notifications.Services;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Academy.ArchitectureTests;

public sealed class NotificationsArchitectureTests
{
    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            typeof(NotificationsModule).Assembly,
            typeof(IEnrollmentNotifications).Assembly,
            typeof(global::Program).Assembly,
            typeof(DbContext).Assembly,
            typeof(ControllerBase).Assembly)
        .Build();

    private static readonly IObjectProvider<IType> Data = Layer("Data");
    private static readonly IObjectProvider<IType> Services = Layer("Services");
    private static readonly IObjectProvider<IType> Presentation = Layer("Presentation");

    [Fact]
    public void Projects_express_contracts_plus_a_single_n_layer_implementation()
    {
        AssertProjectReferences(
            "src/Modules/Notifications/Academy.Notifications.Contracts/Academy.Notifications.Contracts.csproj");
        AssertProjectReferences(
            "src/Modules/Notifications/Academy.Notifications/Academy.Notifications.csproj",
            "Academy.Notifications.Contracts");
    }

    [Fact]
    public void N_layer_dependencies_point_inward_without_clean_architecture_projects()
    {
        Types().That().Are(Data).Should().NotDependOnAny(Services)
            .AndShould().NotDependOnAny(Presentation)
            .Check(Architecture);
        Types().That().Are(Services).Should().NotDependOnAny(Presentation)
            .Check(Architecture);
        Types().That().Are(Presentation).Should().NotDependOnAny(Data)
            .Check(Architecture);
    }

    [Fact]
    public void Contracts_are_technical_free_and_do_not_depend_on_implementation()
    {
        var references = typeof(IEnrollmentNotifications).Assembly.GetReferencedAssemblies();
        Assert.DoesNotContain(references, reference =>
            reference.Name is "Academy.Notifications" or "Microsoft.EntityFrameworkCore" or "Microsoft.AspNetCore.Mvc.Core");
    }

    [Fact]
    public void Only_the_real_services_layer_implements_the_cross_module_contract()
    {
        var implementations = typeof(NotificationsModule).Assembly.GetTypes()
            .Where(type => typeof(IEnrollmentNotifications).IsAssignableFrom(type) && !type.IsInterface)
            .ToArray();

        var implementation = Assert.Single(implementations);
        Assert.Equal(typeof(NotificationService), implementation);
        Assert.StartsWith("Academy.Notifications.Services", implementation.Namespace);
    }

    [Fact]
    public void Notifications_does_not_reference_other_module_implementations()
    {
        var references = typeof(NotificationsModule).Assembly.GetReferencedAssemblies();
        Assert.DoesNotContain(references, reference => reference.Name is
            "Academy.Courses" or "Academy.Learners" or "Academy.Enrollments");
    }

#pragma warning disable CA1859 // The interface keeps the ArchUnit layer declarations concise.
    private static IObjectProvider<IType> Layer(string name) => Types().That()
        .ResideInNamespaceMatching($"^Academy[.]Notifications[.]{name}([.]|$)")
        .As($"Notifications {name}");
#pragma warning restore CA1859

    private static void AssertProjectReferences(string projectPath, params string[] expected)
    {
        var project = XDocument.Load(Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "../../../../..",
            projectPath)));
        var actual = project.Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension(
                (string?)reference.Attribute("Include") ?? string.Empty))
            .OrderBy(name => name, StringComparer.Ordinal);
        Assert.Equal(expected.OrderBy(name => name, StringComparer.Ordinal), actual);
    }
}
