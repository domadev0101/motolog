using System.Reflection;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MotoLog.Modules.History.Contracts;
using MotoLog.Modules.MotorcycleState.Contracts;
using MotoLog.Web.Components;
using MotoLog.Web.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

// AT-8, phase 4: the trial page tells what was saved and what was not, and never shows missing access as empty lists.
// The page is found by its address; the texts are fixed in docs/plans/at-8/test-plan.md, D18.
public sealed class StorageCheckTests : BunitContext
{
    private const string Address = "/dev/storage-check";
    private const string SaveButton = "Save sample item and visit";
    private const string CannotBeOpened = "The data cannot be opened";
    private const string Reason = "Fake reason: the fake disk is full.";

    private static readonly Assembly _pages = typeof(App).Assembly;

    [Fact]
    public void StorageCheck_WhenSaveFails_ShowsNotSavedAndNoRecord()
    {
        // Given a page on which an item cannot be saved
        var items = new FakeItemList { NotSavedReason = Reason };
        var visits = new FakeVisits();
        IRenderedComponent<IComponent> page = RenderPage(Ready(), items, visits);

        // When the sample is saved
        Save(page);

        // Then the item is not saved, with the reason, and nothing is called saved
        page.WaitForAssertion(() => Assert.Contains($"Item: not saved. {Reason}", TextOf(page), StringComparison.Ordinal));
        Assert.DoesNotContain("Item: saved", TextOf(page), StringComparison.Ordinal);
        Assert.DoesNotContain("Visit: saved", TextOf(page), StringComparison.Ordinal);

        // And the visit was not tried, and the page says so
        Assert.Equal(0, visits.Tries);
        Assert.Contains("Visit: not tried, because the item was not saved", TextOf(page), StringComparison.Ordinal);

        // And the item is not shown as a record
        Assert.DoesNotContain(Assert.Single(items.TriedNames), TextOf(page), StringComparison.Ordinal);
        Assert.Contains("No items yet", TextOf(page), StringComparison.Ordinal);
        Assert.Contains("No visits yet", TextOf(page), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("items")]
    [InlineData("visits")]
    public void StorageCheck_WhenListIsNotRead_ShowsCannotBeOpenedAndNoLists(string notRead)
    {
        // Given a page that showed both lists, and one of them can no longer be read
        var items = new FakeItemList();
        var visits = new FakeVisits();
        IRenderedComponent<IComponent> page = RenderPage(Ready(), items, visits);
        page.WaitForAssertion(() => Assert.Equal(["Items", "Visits"], ListHeadingsOf(page)));
        if (notRead == "items")
        {
            items.NotReadReason = Reason;
        }
        else
        {
            visits.NotReadReason = Reason;
        }

        // When the sample is saved and the lists are read again
        Save(page);

        // Then the page says that the data cannot be opened, with the reason
        page.WaitForAssertion(() => Assert.Contains(CannotBeOpened, TextOf(page), StringComparison.Ordinal));
        Assert.Contains(Reason, TextOf(page), StringComparison.Ordinal);

        // And it shows no list, not even an empty one, and no button
        AssertNoListsAndNoButton(page);
        Assert.DoesNotContain(Assert.Single(items.Stored).Name, TextOf(page), StringComparison.Ordinal);

        // And the messages about the save stay
        Assert.Contains("Item: saved", TextOf(page), StringComparison.Ordinal);
        Assert.Contains("Visit: saved", TextOf(page), StringComparison.Ordinal);
    }

    [Fact]
    public void StorageCheck_WhenOnlyVisitFails_ShowsItemSavedAndVisitNotSaved()
    {
        // Given a page on which an item can be saved, but a visit cannot
        var items = new FakeItemList();
        var visits = new FakeVisits { NotSavedReason = Reason };
        IRenderedComponent<IComponent> page = RenderPage(Ready(), items, visits);

        // When the sample is saved
        Save(page);

        // Then each save has its own message
        page.WaitForAssertion(() => Assert.Contains($"Visit: not saved. {Reason}", TextOf(page), StringComparison.Ordinal));
        Assert.Contains("Item: saved", TextOf(page), StringComparison.Ordinal);
        Assert.DoesNotContain("Item: not saved", TextOf(page), StringComparison.Ordinal);
        Assert.DoesNotContain("Visit: saved", TextOf(page), StringComparison.Ordinal);

        // And the item is in its list, and there is no visit
        Assert.Contains(Assert.Single(items.Stored).Name, TextOf(page), StringComparison.Ordinal);
        Assert.DoesNotContain("No items yet", TextOf(page), StringComparison.Ordinal);
        Assert.Contains("No visits yet", TextOf(page), StringComparison.Ordinal);
    }

    [Fact]
    public void StorageCheck_WhenNotReady_ShowsNoListsAndNoButton()
    {
        // Given stored data that could not be opened at the start
        var items = new FakeItemList();
        items.Stored.Add(new ItemView(Guid.Parse("aaaaaaaa-0000-4000-8000-000000000001"), "Fake hidden item"));

        // When the page is opened
        IRenderedComponent<IComponent> page = RenderPage(new StorageStatus.NotReady(Reason), items, new FakeVisits());

        // Then it says that the data cannot be opened, with the reason
        page.WaitForAssertion(() => Assert.Contains(CannotBeOpened, TextOf(page), StringComparison.Ordinal));
        Assert.Contains(Reason, TextOf(page), StringComparison.Ordinal);

        // And it shows no list, not even an empty one, and no button
        AssertNoListsAndNoButton(page);
        Assert.DoesNotContain("Fake hidden item", TextOf(page), StringComparison.Ordinal);
    }

    private static StorageStatus.Ready Ready()
    {
        return new StorageStatus.Ready("/fake-folder/fake.db");
    }

    private static void Save(IRenderedComponent<IComponent> page)
    {
        page.WaitForAssertion(() => Assert.Contains(SaveButton, ButtonsOf(page)));
        page.FindAll("button").Single(button => Normalize(button.TextContent) == SaveButton).Click();
    }

    private static void AssertNoListsAndNoButton(IRenderedComponent<IComponent> page)
    {
        Assert.Empty(ListHeadingsOf(page));
        Assert.DoesNotContain("No items yet", TextOf(page), StringComparison.Ordinal);
        Assert.DoesNotContain("No visits yet", TextOf(page), StringComparison.Ordinal);
        Assert.Empty(ButtonsOf(page));
    }

    private static string[] ButtonsOf(IRenderedComponent<IComponent> page)
    {
        return [.. page.FindAll("button").Select(button => Normalize(button.TextContent))];
    }

    private static string[] ListHeadingsOf(IRenderedComponent<IComponent> page)
    {
        return
        [
            .. page.FindAll("h1, h2, h3, h4")
                .Select(heading => Normalize(heading.TextContent))
                .Where(text => text is "Items" or "Visits"),
        ];
    }

    private static string TextOf(IRenderedComponent<IComponent> page)
    {
        return Normalize(string.Concat(page.Nodes.Select(node => node.TextContent)));
    }

    private static string Normalize(string text)
    {
        return string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private IRenderedComponent<IComponent> RenderPage(StorageStatus status, FakeItemList items, FakeVisits visits)
    {
        Type? pageType = _pages.GetTypes().SingleOrDefault(
            type => type.GetCustomAttributes<RouteAttribute>().Any(route => route.Template == Address));
        Assert.True(pageType is not null, $"There is no page at {Address}.");

        var environment = new FakeDevelopmentEnvironment();
        Services.AddSingleton<IWebHostEnvironment>(environment);
        Services.AddSingleton<IHostEnvironment>(environment);
        Services.AddSingleton(status);
        Services.AddSingleton<IItemList>(items);
        Services.AddSingleton<IVisits>(visits);
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        return Render<IComponent>(builder =>
        {
            builder.OpenComponent(0, pageType);
            builder.CloseComponent();
        });
    }
}
