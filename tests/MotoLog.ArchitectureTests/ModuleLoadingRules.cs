using System.Text.RegularExpressions;
using ArchUnitNET.Domain;
using Xunit;

namespace MotoLog.ArchitectureTests;

/// <summary>
/// Guards the architecture rules against passing without checking anything: every module of the table
/// must be loaded into the architecture and must hold a public contract type and a hidden type.
/// </summary>
public sealed class ModuleLoadingRules
{
    [Fact]
    public void Modules_LoadedAssembliesMatchTheTable()
    {
        string[] fixtureModules = [.. ArchitectureFixture.ModuleAssemblies.Keys.Order(StringComparer.Ordinal)];
        string[] tableModules = [.. ModuleTable.Modules.Order(StringComparer.Ordinal)];

        Assert.Equal(tableModules, fixtureModules);
    }

    [Theory]
    [MemberData(nameof(ModuleTable.ModuleNames), MemberType = typeof(ModuleTable))]
    public void Modules_AreLoadedAndNotEmpty(string module)
    {
        var moduleNamespace = new Regex(ModuleTable.ModuleNamespace(module));
        var contractNamespace = new Regex(ModuleTable.ContractNamespace(module));

        IType[] moduleTypes =
        [
            .. ArchitectureFixture.Architecture.Types
                .Where(type => moduleNamespace.IsMatch(type.Namespace.FullName)),
        ];

        Assert.True(
            moduleTypes.Any(type => contractNamespace.IsMatch(type.Namespace.FullName)
                && type.Visibility == Visibility.Public),
            $"Module {module} has no public type in its Contracts namespace, so AR4, AR7 and AR8 could pass without checking anything.");
        Assert.True(
            moduleTypes.Any(type => !contractNamespace.IsMatch(type.Namespace.FullName)),
            $"Module {module} has no type outside Contracts, so AR4 could pass without checking anything.");
    }

    [Fact]
    public void Web_IsLoadedAndNotEmpty()
    {
        Assert.Contains(
            ArchitectureFixture.Architecture.Types,
            type => type.Assembly.FullName == ArchitectureFixture.WebAssembly.FullName);
    }
}
