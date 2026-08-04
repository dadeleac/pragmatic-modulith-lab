using Academy.Courses.Contracts;
using Academy.Courses.Domain;
using Academy.Database;
using Academy.Learners.Contracts;
using Academy.Learners.Domain;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnitV3;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Academy.ArchitectureTests;

internal sealed class ModuleArchitectureRules(
    string moduleNamespace,
    System.Type implementationMarker,
    System.Type contractsMarker)
{
    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            typeof(Course).Assembly,
            typeof(CourseDto).Assembly,
            typeof(Learner).Assembly,
            typeof(LearnerDto).Assembly,
            typeof(global::Program).Assembly,
            typeof(DbContext).Assembly,
            typeof(ControllerBase).Assembly,
            typeof(NpgsqlConnection).Assembly,
            typeof(DatabaseSession).Assembly)
        .Build();

    private readonly IObjectProvider<IType> domain = Types().That()
        .ResideInNamespaceMatching(NamespacePattern(moduleNamespace, "Domain"))
        .As($"{moduleNamespace} domain");
    private readonly IObjectProvider<IType> application = Types().That()
        .ResideInNamespaceMatching(NamespacePattern(moduleNamespace, "Application"))
        .As($"{moduleNamespace} application");
    private readonly IObjectProvider<IType> infrastructure = Types().That()
        .ResideInNamespaceMatching(NamespacePattern(moduleNamespace, "Infrastructure"))
        .As($"{moduleNamespace} infrastructure");
    private readonly IObjectProvider<IType> presentation = Types().That()
        .ResideInNamespaceMatching(NamespacePattern(moduleNamespace, "Presentation"))
        .As($"{moduleNamespace} presentation");
    private readonly IObjectProvider<IType> contracts = Types().That()
        .ResideInAssembly(contractsMarker.Assembly.GetName().Name!)
        .As($"{moduleNamespace} contracts");
    private readonly IObjectProvider<IType> implementation = Types().That()
        .ResideInAssembly(implementationMarker.Assembly.GetName().Name!)
        .As($"{moduleNamespace} implementation");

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

    private static readonly IObjectProvider<IType> SharedDatabase = Types().That()
        .ResideInAssembly(typeof(DatabaseSession).Assembly.GetName().Name!)
        .As("Academy.Database");

    public void AssertDomainDoesNotDependOnOuterLayers()
    {
        Types().That().Are(domain).Should().NotDependOnAny(application)
            .AndShould().NotDependOnAny(infrastructure)
            .AndShould().NotDependOnAny(presentation)
            .AndShould().NotDependOnAny(contracts)
            .AndShould().NotDependOnAny(Api)
            .Check(Architecture);
    }

    public void AssertApplicationDoesNotDependOnAdapters()
    {
        Types().That().Are(application).Should().NotDependOnAny(infrastructure)
            .AndShould().NotDependOnAny(presentation)
            .AndShould().NotDependOnAny(Api)
            .Check(Architecture);
    }

    public void AssertCoreAndContractsDoNotDependOnTechnicalAdapters()
    {
        Types().That().Are(domain).Should().NotDependOnAny(EntityFrameworkCore)
            .AndShould().NotDependOnAny(AspNetCore)
            .AndShould().NotDependOnAny(PostgreSql)
            .AndShould().NotDependOnAny(SharedDatabase)
            .Check(Architecture);

        Types().That().Are(application).Should().NotDependOnAny(EntityFrameworkCore)
            .AndShould().NotDependOnAny(AspNetCore)
            .AndShould().NotDependOnAny(PostgreSql)
            .AndShould().NotDependOnAny(SharedDatabase)
            .Check(Architecture);

        Types().That().Are(contracts).Should().NotDependOnAny(EntityFrameworkCore)
            .AndShould().NotDependOnAny(AspNetCore)
            .AndShould().NotDependOnAny(PostgreSql)
            .AndShould().NotDependOnAny(SharedDatabase)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    public void AssertInfrastructureAndPresentationAreIndependentAdapters()
    {
        Types().That().Are(infrastructure).Should().NotDependOnAny(presentation)
            .And(Types().That().Are(presentation).Should().NotDependOnAny(infrastructure))
            .Check(Architecture);
    }

    public void AssertAcademyDatabaseIsOnlyUsedByInfrastructure()
    {
        Types().That().Are(presentation).Should().NotDependOnAny(SharedDatabase)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    public void AssertContractsDoNotDependOnImplementation()
    {
        Types().That().Are(contracts).Should().NotDependOnAny(domain)
            .AndShould().NotDependOnAny(application)
            .AndShould().NotDependOnAny(infrastructure)
            .AndShould().NotDependOnAny(presentation)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    public void AssertApiIsOnlyACompositionRoot()
    {
        Types().That().Are(Api).Should().NotDependOnAny(domain)
            .AndShould().NotDependOnAny(application)
            .AndShould().NotDependOnAny(infrastructure)
            .AndShould().NotDependOnAny(presentation)
            .AndShould().NotDependOnAny(contracts)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    public void AssertUseCasesResideInApplication()
    {
        var useCases = implementationMarker.Assembly.GetTypes()
            .Where(type => type.Name.EndsWith("UseCase", StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(useCases);
        Assert.All(useCases, type => Assert.StartsWith($"{moduleNamespace}.Application.", type.Namespace));
    }

    public void AssertPersistencePortsAreOwnedAndImplemented(params System.Type[] ports)
    {
        var infrastructureTypes = implementationMarker.Assembly.GetTypes()
            .Where(type => type.Namespace?.StartsWith(
                $"{moduleNamespace}.Infrastructure",
                StringComparison.Ordinal) == true)
            .ToArray();

        Assert.All(ports, port =>
        {
            Assert.StartsWith($"{moduleNamespace}.Application.", port.Namespace);
            Assert.Contains(infrastructureTypes, port.IsAssignableFrom);
        });
    }

    public void AssertDoesNotDependOnOtherModule(
        System.Type otherImplementation,
        System.Type otherContracts)
    {
        var otherImplementationTypes = Types().That()
            .ResideInAssembly(otherImplementation.Assembly.GetName().Name!);
        var otherContractTypes = Types().That()
            .ResideInAssembly(otherContracts.Assembly.GetName().Name!);

        Types().That().Are(implementation).Should().NotDependOnAny(otherImplementationTypes)
            .AndShould().NotDependOnAny(otherContractTypes)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);

        Types().That().Are(contracts).Should().NotDependOnAny(otherImplementationTypes)
            .AndShould().NotDependOnAny(otherContractTypes)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    private static string NamespacePattern(string rootNamespace, string layer) =>
        $"^{rootNamespace.Replace(".", "[.]", StringComparison.Ordinal)}[.]{layer}([.]|$)";
}
