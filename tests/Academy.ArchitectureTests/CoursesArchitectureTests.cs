using Academy.Courses.Application.CreateCourse;
using Academy.Courses.Application.GetCourseById;
using Academy.Courses.Application.ListCourses;
using Academy.Courses.Contracts;
using Academy.Courses.Domain;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Academy.ArchitectureTests;

public sealed class CoursesArchitectureTests
{
    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            typeof(Course).Assembly,
            typeof(CourseDto).Assembly,
            typeof(global::Program).Assembly,
            typeof(DbContext).Assembly,
            typeof(ControllerBase).Assembly,
            typeof(NpgsqlConnection).Assembly)
        .Build();

    private static readonly IObjectProvider<IType> Domain = Types().That()
        .ResideInNamespaceMatching("^Academy[.]Courses[.]Domain([.]|$)")
        .As("Course domain");

    private static readonly IObjectProvider<IType> Application = Types().That()
        .ResideInNamespaceMatching("^Academy[.]Courses[.]Application([.]|$)")
        .As("Course application");

    private static readonly IObjectProvider<IType> Infrastructure = Types().That()
        .ResideInNamespaceMatching("^Academy[.]Courses[.]Infrastructure([.]|$)")
        .As("Course infrastructure");

    private static readonly IObjectProvider<IType> Presentation = Types().That()
        .ResideInNamespaceMatching("^Academy[.]Courses[.]Presentation([.]|$)")
        .As("Course presentation");

    private static readonly IObjectProvider<IType> Contracts = Types().That()
        .ResideInAssembly(typeof(CourseDto).Assembly.GetName().Name!)
        .As("Course contracts");

    private static readonly IObjectProvider<IType> Api = Types().That()
        .ResideInAssembly(typeof(global::Program).Assembly.GetName().Name!)
        .As("API host");

    private static readonly IObjectProvider<IType> EntityFrameworkCore = Types().That()
        .ResideInAssembly(typeof(DbContext).Assembly.GetName().Name!)
        .As("EF Core");

    private static readonly IObjectProvider<IType> AspNetCore = Types().That()
        .ResideInAssembly(typeof(ControllerBase).Assembly.GetName().Name!)
        .As("ASP.NET Core MVC");

    private static readonly IObjectProvider<IType> PostgreSql = Types().That()
        .ResideInAssembly(typeof(NpgsqlConnection).Assembly.GetName().Name!)
        .As("Npgsql");

    [Fact]
    public void Domain_does_not_depend_on_outer_layers()
    {
        Types().That().Are(Domain).Should().NotDependOnAny(Application)
            .AndShould().NotDependOnAny(Infrastructure)
            .AndShould().NotDependOnAny(Presentation)
            .AndShould().NotDependOnAny(Contracts)
            .AndShould().NotDependOnAny(Api)
            .Check(Architecture);
    }

    [Fact]
    public void Application_does_not_depend_on_adapters()
    {
        Types().That().Are(Application).Should().NotDependOnAny(Infrastructure)
            .AndShould().NotDependOnAny(Presentation)
            .AndShould().NotDependOnAny(Api)
            .Check(Architecture);
    }

    [Fact]
    public void Core_and_contracts_do_not_depend_on_technical_adapters()
    {
        Types().That().Are(Domain).Should().NotDependOnAny(EntityFrameworkCore)
            .AndShould().NotDependOnAny(AspNetCore)
            .AndShould().NotDependOnAny(PostgreSql)
            .Check(Architecture);

        Types().That().Are(Application).Should().NotDependOnAny(EntityFrameworkCore)
            .AndShould().NotDependOnAny(AspNetCore)
            .AndShould().NotDependOnAny(PostgreSql)
            .Check(Architecture);

        Types().That().Are(Contracts).Should().NotDependOnAny(EntityFrameworkCore)
            .AndShould().NotDependOnAny(AspNetCore)
            .AndShould().NotDependOnAny(PostgreSql)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void Infrastructure_and_presentation_are_independent_adapters()
    {
        Types().That().Are(Infrastructure).Should().NotDependOnAny(Presentation)
            .And(Types().That().Are(Presentation).Should().NotDependOnAny(Infrastructure))
            .Check(Architecture);
    }

    [Fact]
    public void Contracts_do_not_depend_on_the_module_implementation()
    {
        Types().That().Are(Contracts).Should().NotDependOnAny(Domain)
            .AndShould().NotDependOnAny(Application)
            .AndShould().NotDependOnAny(Infrastructure)
            .AndShould().NotDependOnAny(Presentation)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void Api_is_only_a_composition_root()
    {
        Types().That().Are(Api).Should().NotDependOnAny(Domain)
            .AndShould().NotDependOnAny(Application)
            .AndShould().NotDependOnAny(Infrastructure)
            .AndShould().NotDependOnAny(Presentation)
            .AndShould().NotDependOnAny(Contracts)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Fact]
    public void Use_cases_reside_in_application()
    {
        Classes().That().HaveNameEndingWith("UseCase")
            .Should().ResideInNamespaceMatching("^Academy[.]Courses[.]Application([.]|$)")
            .Check(Architecture);
    }

    [Fact]
    public void Persistence_ports_are_owned_by_application_and_implemented_by_infrastructure()
    {
        System.Type[] ports =
        [
            typeof(ICreateCoursePersistence),
            typeof(IGetCourseByIdReader),
            typeof(IListCoursesReader)
        ];

        var infrastructureTypes = typeof(Course).Assembly.GetTypes()
            .Where(type => type.Namespace?.StartsWith(
                "Academy.Courses.Infrastructure",
                StringComparison.Ordinal) == true)
            .ToArray();

        Assert.All(ports, port =>
        {
            Assert.StartsWith("Academy.Courses.Application.", port.Namespace);
            Assert.Contains(infrastructureTypes, port.IsAssignableFrom);
        });
    }
}
