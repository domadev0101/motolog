using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace MotoLog.ArchitectureTests;

/// <summary>
/// The one table of allowed dependencies (docs/domain/model-rules.md, section 4).
/// Every forbidden direction is computed from it, so a participant that is not in the table
/// gets every direction forbidden and turns the tests red.
/// To allow a new dependency, the expert adds it to section 4 first; only then is it added here.
/// </summary>
internal static class ModuleTable
{
    public const string Web = "Web";

    private static readonly IReadOnlyDictionary<string, string[]> AllowedByParticipant =
        new Dictionary<string, string[]>
        {
            ["MotorcycleState"] = [],
            ["DocumentIntake"] = ["MotorcycleState", "History"],
            ["History"] = ["MotorcycleState"],
            ["Reminders"] = ["MotorcycleState", "History"],
            [Web] = ["MotorcycleState", "DocumentIntake", "History", "Reminders"],
        };

    /// <summary>The domain modules (the table rows except Web).</summary>
    public static IReadOnlyList<string> Modules { get; } =
        [.. AllowedByParticipant.Keys.Where(name => name != Web)];

    /// <summary>The modules and Web.</summary>
    public static IReadOnlyList<string> Participants { get; } = [.. AllowedByParticipant.Keys];

    public static bool IsAllowed(string from, string to) =>
        AllowedByParticipant.TryGetValue(from, out string[]? allowed) && allowed.Contains(to);

    /// <summary>Every ordered pair (from, to) of different participants that is not allowed.</summary>
    public static IReadOnlyList<(string From, string To)> Forbidden { get; } =
    [
        .. from source in Participants
           from target in Participants
           where source != target && !IsAllowed(source, target)
           select (source, target),
    ];

    public static string ModuleNamespace(string module) =>
        $@"^MotoLog\.Modules\.{module}(\..+)?$";

    public static string ContractNamespace(string module) =>
        $@"^MotoLog\.Modules\.{module}\.Contracts(\..+)?$";

    public const string AnyModuleNamespace = @"^MotoLog\.Modules\.[^.]+(\..+)?$";

    public const string AnyContractNamespace = @"^MotoLog\.Modules\.[^.]+\.Contracts(\..+)?$";

    /// <summary>The types of a participant: a module by namespace, Web by assembly.</summary>
    public static IObjectProvider<IType> TypesOf(string participant) =>
        participant == Web
            ? Types().That().ResideInAssembly(ArchitectureFixture.WebAssembly).As("MotoLog.Web types")
            : Types().That().ResideInNamespaceMatching(ModuleNamespace(participant)).As($"{participant} types");

    public static TheoryData<string> ModuleNames()
    {
        var data = new TheoryData<string>();
        foreach (string module in Modules)
        {
            data.Add(module);
        }

        return data;
    }

    public static TheoryData<string, string> ForbiddenPairs()
    {
        var data = new TheoryData<string, string>();
        foreach ((string from, string to) in Forbidden)
        {
            data.Add(from, to);
        }

        return data;
    }
}
