using System.Text.RegularExpressions;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.xUnitV3;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace MotoLog.ArchitectureTests;

/// <summary>
/// Boundary rules AR1 to AR5 and AR7 to AR9 of docs/domain/model-rules.md (section 3).
/// AR6 is checked only together with the feature. The allowed dependencies come from <see cref="ModuleTable"/>.
/// </summary>
public sealed partial class ModuleBoundaryRules
{
    private const string RulesDocument = "docs/domain/model-rules.md";

    private static readonly IObjectProvider<IType> AllModuleTypes =
        Types().That().ResideInNamespaceMatching(ModuleTable.AnyModuleNamespace).As("all module types");

    private static readonly IObjectProvider<IType> WebTypes = ModuleTable.TypesOf(ModuleTable.Web);

    private static string AnyOf(IEnumerable<string> modules) =>
        $@"^MotoLog\.Modules\.({string.Join("|", modules)})(\..+)?$";

    [Theory]
    [MemberData(nameof(ModuleTable.ModuleNames), MemberType = typeof(ModuleTable))]
    public void AR1_ModuleAssemblyHoldsOnlyTypesOfItsOwnNamespace(string module)
    {
        IArchRule rule = Types()
            .That().ResideInAssembly(ArchitectureFixture.ModuleAssemblies[module])
            .Should().ResideInNamespaceMatching(ModuleTable.ModuleNamespace(module))
            .Because($"AR1: every concept belongs to exactly one module ({RulesDocument} section 3)");

        rule.Check(ArchitectureFixture.Architecture);
    }

    [Theory]
    [MemberData(nameof(ModuleTable.ModuleNames), MemberType = typeof(ModuleTable))]
    public void AR1_ModuleNamespaceLivesOnlyInItsOwnAssembly(string module)
    {
        IArchRule rule = Types()
            .That().ResideInNamespaceMatching(ModuleTable.ModuleNamespace(module))
            .Should().ResideInAssembly(ArchitectureFixture.ModuleAssemblies[module])
            .Because($"AR1: every concept belongs to exactly one module ({RulesDocument} section 3)");

        rule.Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void AR2_MotorcycleStateDependsOnNoOtherModuleNorWeb()
    {
        IObjectProvider<IType> others = Types()
            .That().ResideInNamespaceMatching(AnyOf(ModuleTable.Modules.Where(module => module != "MotorcycleState")))
            .Or().ResideInAssembly(ArchitectureFixture.WebAssembly)
            .As("other modules and Web");

        IArchRule rule = Types()
            .That().Are(ModuleTable.TypesOf("MotorcycleState"))
            .Should().NotDependOnAnyTypesThat().Are(others)
            .Because($"AR2: the core depends on no other module ({RulesDocument} section 3)");

        rule.Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void AR3_ModulesHaveNoDependencyCycles()
    {
        // AR3: a cycle ties two models together (docs/domain/model-rules.md section 3).
        // Slices().Matching("MotoLog.Modules.(*)") cannot be used: "(*)" never puts the root namespace of a module
        // and its Contracts namespace into one slice, and every dependency between modules ends in Contracts,
        // so a real cycle between two modules is not seen (proven red/green with a deliberate cycle).
        // The module graph is therefore built from the real type dependencies.
        var edges = new HashSet<(string From, string To)>();
        foreach (IType type in ArchitectureFixture.Architecture.Types)
        {
            if (ModuleOf(type) is not { } from)
            {
                continue;
            }

            foreach (IType target in type.Dependencies.Select(dependency => dependency.Target))
            {
                if (ModuleOf(target) is { } to && to != from)
                {
                    edges.Add((from, to));
                }
            }
        }

        // Repeatedly remove modules that depend on no remaining module; what is left lies on or before a cycle.
        var remaining = new HashSet<string>(edges.Select(edge => edge.From).Concat(edges.Select(edge => edge.To)));
        while (remaining.RemoveWhere(module => !edges.Any(edge => edge.From == module && remaining.Contains(edge.To))) > 0)
        {
        }

        Assert.True(
            remaining.Count == 0,
            $"AR3: a cycle ties two models together ({RulesDocument} section 3). "
            + $"Modules on or before a cycle: {string.Join(", ", remaining.Order(StringComparer.Ordinal))}. "
            + $"Dependencies: {string.Join("; ", edges.Where(edge => remaining.Contains(edge.From) && remaining.Contains(edge.To)).Select(edge => $"{edge.From} -> {edge.To}"))}.");
    }

    private static string? ModuleOf(IType type)
    {
        Match match = ModuleNameInNamespace().Match(type.Namespace.FullName);
        return match.Success ? match.Groups[1].Value : null;
    }

    [GeneratedRegex(@"^MotoLog\.Modules\.([^.]+)(\..+)?$")]
    private static partial Regex ModuleNameInNamespace();

    [Theory]
    [MemberData(nameof(ModuleTable.ModuleNames), MemberType = typeof(ModuleTable))]
    public void AR4_OtherModulesDependOnlyOnTheContractOf(string module)
    {
        IObjectProvider<IType> hiddenTypes = Types()
            .That().ResideInNamespaceMatching(ModuleTable.ModuleNamespace(module))
            .And().DoNotResideInNamespaceMatching(ModuleTable.ContractNamespace(module))
            .As($"{module} types outside Contracts");

        IArchRule rule = Types()
            .That().ResideInNamespaceMatching(ModuleTable.AnyModuleNamespace)
            .And().DoNotResideInNamespaceMatching(ModuleTable.ModuleNamespace(module))
            .Should().NotDependOnAnyTypesThat().Are(hiddenTypes)
            .Because($"AR4: a module uses another module only through its contract ({RulesDocument} section 3)");

        rule.Check(ArchitectureFixture.Architecture);
    }

    [Theory]
    [MemberData(nameof(ModuleTable.ModuleNames), MemberType = typeof(ModuleTable))]
    public void AR4_TypesOutsideContractsAreNotPublicIn(string module)
    {
        IArchRule rule = Types()
            .That().ResideInNamespaceMatching(ModuleTable.ModuleNamespace(module))
            .And().DoNotResideInNamespaceMatching(ModuleTable.ContractNamespace(module))
            .Should().NotBePublic()
            .Because($"AR4: everything except the contract stays hidden ({RulesDocument} section 3)");

        rule.Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void AR5_NoOtherModuleDependsOnReminders()
    {
        IArchRule rule = Types()
            .That().ResideInNamespaceMatching(AnyOf(ModuleTable.Modules.Where(module => module != "Reminders")))
            .Should().NotDependOnAnyTypesThat().Are(ModuleTable.TypesOf("Reminders"))
            .Because(
                "AR5 (direction only): Reminders listens and sends no command to other modules "
                + $"({RulesDocument} section 3); 'a booking clears no item' is a behavior test with the feature");

        rule.Check(ArchitectureFixture.Architecture);
    }

    [Theory]
    [MemberData(nameof(ModuleTable.ForbiddenPairs), MemberType = typeof(ModuleTable))]
    public void AR7_ForbiddenDependencyDoesNotExistInTypes(string from, string to)
    {
        IArchRule rule = Types()
            .That().Are(ModuleTable.TypesOf(from))
            .Should().NotDependOnAnyTypesThat().Are(ModuleTable.TypesOf(to))
            .Because($"AR7: {from} -> {to} is not in the allowed table ({RulesDocument} section 4)");

        rule.Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void AR8_WebUsesOnlyContractsOfModules()
    {
        IObjectProvider<IType> hiddenTypes = Types()
            .That().ResideInNamespaceMatching(ModuleTable.AnyModuleNamespace)
            .And().DoNotResideInNamespaceMatching(ModuleTable.AnyContractNamespace)
            .As("module types outside Contracts");

        IArchRule rule = Types()
            .That().Are(WebTypes)
            .Should().NotDependOnAnyTypesThat().Are(hiddenTypes)
            .Because($"AR8: Web uses only the public contracts of the modules ({RulesDocument} section 3)");

        rule.Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void AR9_NoModuleDependsOnWeb()
    {
        IArchRule rule = Types()
            .That().Are(AllModuleTypes)
            .Should().NotDependOnAnyTypesThat().Are(WebTypes)
            .Because($"AR9: no module depends on Web ({RulesDocument} section 3)");

        rule.Check(ArchitectureFixture.Architecture);
    }
}
