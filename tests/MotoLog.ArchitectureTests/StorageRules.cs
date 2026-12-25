using System.Text.RegularExpressions;
using ArchUnitNET.Domain;
using Xunit;

namespace MotoLog.ArchitectureTests;

/// <summary>
/// EF Core and SQLite stay inside the Storage namespace of a module (docs/plans/at-8/plan.md, Decisions).
/// The rules read the type dependencies directly, because EF Core is not one of the loaded assemblies.
/// </summary>
public sealed partial class StorageRules
{
    [Fact]
    public void EfCore_IsUsedOnlyInStorage()
    {
        IType[] types =
        [
            .. ArchitectureFixture.Architecture.Types.Where(type => IsModuleType(type) || IsWebType(type)),
        ];

        string[] violations =
        [
            .. types
                .Where(type => !IsStorageType(type))
                .SelectMany(type => EfCoreTypesUsedBy(type).Select(used => $"{type.FullName} -> {used}"))
                .Distinct()
                .Order(StringComparer.Ordinal),
        ];

        Assert.True(
            violations.Length == 0,
            $"EF Core and SQLite may be used only in the Storage namespace of a module. Violations: {string.Join("; ", violations)}.");
        Assert.True(
            types.Any(IsStorageType),
            "No module has a type in a Storage namespace, so this rule would pass without checking anything.");
    }

    [Theory]
    [InlineData("MotorcycleState")]
    [InlineData("History")]
    public void Storage_UsesEfCore(string module)
    {
        IType[] storageTypes =
        [
            .. ArchitectureFixture.Architecture.Types
                .Where(type => IsStorageType(type) && Regex.IsMatch(type.Namespace.FullName, ModuleTable.ModuleNamespace(module))),
        ];

        Assert.True(
            storageTypes.Any(type => EfCoreTypesUsedBy(type).Any()),
            $"No Storage type of {module} uses EF Core ({storageTypes.Length} Storage types found), "
            + "so EfCore_IsUsedOnlyInStorage has nothing to guard there.");
    }

    private static bool IsModuleType(IType type)
    {
        return Regex.IsMatch(type.Namespace.FullName, ModuleTable.AnyModuleNamespace);
    }

    private static bool IsWebType(IType type)
    {
        return type.Assembly.FullName == ArchitectureFixture.WebAssembly.FullName;
    }

    private static bool IsStorageType(IType type)
    {
        return StorageNamespace().IsMatch(type.Namespace.FullName);
    }

    private static IEnumerable<string> EfCoreTypesUsedBy(IType type)
    {
        return type.Dependencies
            .Select(dependency => dependency.Target)
            .Where(target => IsEfCoreType(target) || (target is Class { BaseClass: { } parent } && IsEfCoreType(parent)))
            .Select(target => target.FullName)
            .Distinct();
    }

    // The module's own context counts too: it is an EF Core type by its base class.
    private static bool IsEfCoreType(IType type)
    {
        return EfCoreName().IsMatch(type.FullName) || EfCoreName().IsMatch(type.Assembly.Name);
    }

    [GeneratedRegex(@"^MotoLog\.Modules\.[^.]+\.Storage(\..+)?$")]
    private static partial Regex StorageNamespace();

    // Also matched against the assembly: AddDbContext, for example, is in the namespace Microsoft.Extensions.DependencyInjection.
    [GeneratedRegex(@"^(Microsoft\.EntityFrameworkCore|Microsoft\.Data\.Sqlite)([.,].*)?$")]
    private static partial Regex EfCoreName();
}
