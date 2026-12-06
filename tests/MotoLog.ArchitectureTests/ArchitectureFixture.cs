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

    public static Architecture Architecture { get; } =
        new ArchLoader().LoadAssemblies(WebAssembly).Build();
}
