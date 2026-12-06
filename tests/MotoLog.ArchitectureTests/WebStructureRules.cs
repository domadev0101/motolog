using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.xUnitV3;
using Microsoft.AspNetCore.Components;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static ArchUnitNET.Fluent.Slices.SliceRuleDefinition;

namespace MotoLog.ArchitectureTests;

public sealed class WebStructureRules
{
    private static readonly IObjectProvider<IType> WebTypes =
        Types().That().ResideInAssembly(ArchitectureFixture.WebAssembly).As("MotoLog.Web types");

    [Fact]
    public void BlazorComponents_ResideInComponentsNamespace()
    {
        IArchRule rule = Classes()
            .That().AreAssignableTo(typeof(ComponentBase))
            .Should().ResideInNamespaceMatching(@"^MotoLog\.Web\.Components(\..+)?$")
            .Because("all UI components live under Components/ so module boundaries stay visible");

        rule.Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void WebAssembly_DoesNotDependOnTestFrameworks()
    {
        IArchRule rule = Types()
            .That().Are(WebTypes)
            .Should().NotDependOnAnyTypesThat().ResideInNamespaceMatching(@"^(Xunit|Bunit|ArchUnitNET)(\..+)?$")
            .Because("test frameworks must never leak into production code");

        rule.Check(ArchitectureFixture.Architecture);
    }

    [Fact]
    public void TopLevelSlicesOfWeb_HaveNoCycles()
    {
        IArchRule rule = Slices()
            .Matching("MotoLog.Web.(*)")
            .Should().BeFreeOfCycles();

        rule.Check(ArchitectureFixture.Architecture);
    }
}
