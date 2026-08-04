using Academy.Courses.Contracts;
using Academy.Courses.Domain;
using Academy.Learners.Application.Directory;
using Academy.Learners.Application.GetLearnerById;
using Academy.Learners.Application.ListLearners;
using Academy.Learners.Application.RegisterLearner;
using Academy.Learners.Contracts;
using Academy.Learners.Domain;

namespace Academy.ArchitectureTests;

public sealed class LearnersArchitectureTests
{
    private static readonly ModuleArchitectureRules Module = new(
        "Academy.Learners",
        typeof(Learner),
        typeof(LearnerDto));

    [Fact]
    public void Domain_does_not_depend_on_outer_layers() =>
        Module.AssertDomainDoesNotDependOnOuterLayers();

    [Fact]
    public void Application_does_not_depend_on_adapters() =>
        Module.AssertApplicationDoesNotDependOnAdapters();

    [Fact]
    public void Core_and_contracts_do_not_depend_on_technical_adapters() =>
        Module.AssertCoreAndContractsDoNotDependOnTechnicalAdapters();

    [Fact]
    public void Infrastructure_and_presentation_are_independent_adapters() =>
        Module.AssertInfrastructureAndPresentationAreIndependentAdapters();

    [Fact]
    public void Academy_database_is_used_only_by_infrastructure() =>
        Module.AssertAcademyDatabaseIsOnlyUsedByInfrastructure();

    [Fact]
    public void Contracts_do_not_depend_on_the_module_implementation() =>
        Module.AssertContractsDoNotDependOnImplementation();

    [Fact]
    public void Api_is_only_a_composition_root() =>
        Module.AssertApiIsOnlyACompositionRoot();

    [Fact]
    public void Use_cases_reside_in_application() =>
        Module.AssertUseCasesResideInApplication();

    [Fact]
    public void Persistence_ports_are_owned_by_application_and_implemented_by_infrastructure() =>
        Module.AssertPersistencePortsAreOwnedAndImplemented(
            typeof(IRegisterLearnerPersistence),
            typeof(IGetLearnerByIdReader),
            typeof(IListLearnersReader),
            typeof(ILearnerExistencePersistence));

    [Fact]
    public void Module_does_not_depend_on_courses() =>
        Module.AssertDoesNotDependOnOtherModule(typeof(Course), typeof(CourseDto));
}
