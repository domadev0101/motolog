using Bunit;
using MotoLog.Web.Components.Pages;
using Xunit;

namespace MotoLog.Web.Tests.Components;

public sealed class CounterTests : BunitContext
{
    [Fact]
    public void Counter_StartsAtZero()
    {
        var cut = Render<Counter>();

        Assert.Equal("Current count: 450", cut.Find("p[role=status]").TextContent);
    }

    [Fact]
    public void Counter_ClickingButton_IncrementsCount()
    {
        var cut = Render<Counter>();

        cut.Find("button").Click();
        cut.Find("button").Click();

        Assert.Equal("Current count: 2", cut.Find("p[role=status]").TextContent);
    }
}
