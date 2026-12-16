using System.Reflection;
using ArchUnitNET.Loader;
using MotoLog.Web.Components;
using Architecture = ArchUnitNET.Domain.Architecture;

namespace MotoLog.ArchitectureTests;

/// <summary>
/// Loads the production assemblies once for all architecture rules.
/// Add further assemblies here when new projects (for example domain modules) are introduced.
/// </summary>
internal static class ArchitectureFixture
{
    public static Assembly WebAssembly { get; } = typeof(App).Assembly;

    /// <summary>The module assemblies by module name (the names used in <see cref="ModuleTable"/>).</summary>
    public static IReadOnlyDictionary<string, Assembly> ModuleAssemblies { get; } =
        new Dictionary<string, Assembly>
        {
            ["MotorcycleState"] = typeof(MotoLog.Modules.MotorcycleState.Contracts.ModuleMarker).Assembly,
            ["DocumentIntake"] = typeof(MotoLog.Modules.DocumentIntake.Contracts.ModuleMarker).Assembly,
            ["History"] = typeof(MotoLog.Modules.History.Contracts.ModuleMarker).Assembly,
            ["Reminders"] = typeof(MotoLog.Modules.Reminders.Contracts.ModuleMarker).Assembly,
        };

    public static Architecture Architecture { get; } =
        new ArchLoader().LoadAssemblies([WebAssembly, .. ModuleAssemblies.Values]).Build();
}
