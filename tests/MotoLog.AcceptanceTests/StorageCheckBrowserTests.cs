using System.Text.RegularExpressions;
using Microsoft.Playwright;
using MotoLog.Modules.History.Contracts;
using MotoLog.Modules.MotorcycleState.Contracts;
using Xunit;
using static Microsoft.Playwright.Assertions;

namespace MotoLog.AcceptanceTests;

// AT-8, phase 4: the whole path of the user in a real browser, with a real restart of the app.
// These tests run in CI. The gate on the server has no browser and leaves them out by this trait; they are never skipped.
[Trait("Category", "Browser")]
public sealed partial class StorageCheckBrowserTests : IAsyncLifetime
{
    private const string CannotBeOpened = "The data cannot be opened";

    private static readonly TimeSpan _driverLimit = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan _interactiveLimit = TimeSpan.FromSeconds(30);

    private readonly TemporaryHome _home = new();
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private RunningApp? _app;

    public async ValueTask InitializeAsync()
    {
        // With a limit: when the driver of Playwright cannot start, this call can wait without end instead of failing.
        _playwright = await Playwright.CreateAsync().WaitAsync(_driverLimit, TestContext.Current.CancellationToken);

        // No name except localhost can be found, so the browser reaches nothing outside this machine.
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Args = ["--host-resolver-rules=MAP * ~NOTFOUND , EXCLUDE localhost"],
        });
    }

    [Fact]
    public async Task SavedRecords_AfterRestart_AreShownUnchanged()
    {
        // Given a sample item and visit, saved on the page
        await StartAppAsync();
        IPage before = await OpenPageAsync();
        await SaveSampleAsync(before);
        string file = _home.FindDatabaseFile();
        (ItemView item, VisitView visit) = await ReadStoredAsync(file);
        string shownBefore = await ReadRecordsAsync(await OpenPageAsync(), item, visit);

        // When the app is stopped and started again
        await StopAppAsync();
        await StartAppAsync();
        IPage after = await OpenPageAsync();

        // Then the page shows the same records, from the same file
        string shownAfter = await ReadRecordsAsync(after, item, visit);
        Assert.Equal(shownBefore, shownAfter);
        await Expect(Content(after)).ToContainTextAsync($"Database file: {file}");
        Assert.Equal(file, _home.FindDatabaseFile());

        // And the file holds the same records
        await AssertStoredAsync(file, item, visit);
    }

    [Fact]
    public async Task Save_WhenFileIsLocked_ShowsNotSavedAndKeepsLists()
    {
        // Given saved records and a file that lost its write permission while the app is running
        await StartAppAsync();
        IPage page = await OpenPageAsync();
        await SaveSampleAsync(page);
        string file = _home.FindDatabaseFile();
        (ItemView item, VisitView visit) = await ReadStoredAsync(file);
        await ReadRecordsAsync(page, item, visit);
        int shownBefore = CountOf(item.Name, await Content(page).InnerTextAsync());
        TemporaryHome.Lock(file);

        // When the sample is saved again
        await SaveButton(page).ClickAsync();

        // Then the page says that it is not saved, and that the visit was not tried
        await Expect(Content(page)).ToContainTextAsync(NotSavedWithReason());
        await Expect(Content(page)).ToContainTextAsync("Visit: not tried, because the item was not saved");
        await Expect(Content(page)).Not.ToContainTextAsync("Item: saved");
        await Expect(Content(page)).Not.ToContainTextAsync("Visit: saved");

        // And the lists still show the old records, and nothing more
        await ReadRecordsAsync(page, item, visit);
        Assert.Equal(shownBefore, CountOf(item.Name, await Content(page).InnerTextAsync()));
        await AssertStoredAsync(file, item, visit);
    }

    [Fact]
    public async Task Restart_WhenFileIsLocked_CannotBeOpenedUntilUnlocked()
    {
        // Given saved records and a file that lost its write permission while the app was stopped
        await StartAppAsync();
        await SaveSampleAsync(await OpenPageAsync());
        string file = _home.FindDatabaseFile();
        (ItemView item, VisitView visit) = await ReadStoredAsync(file);
        string shownBefore = await ReadRecordsAsync(await OpenPageAsync(), item, visit);
        await StopAppAsync();
        TemporaryHome.Lock(file);

        // When the app is started
        await StartAppAsync();
        IPage locked = await OpenPageAsync();

        // Then it runs, and the page says that the data cannot be opened, without lists and without the button
        await Expect(Content(locked)).ToContainTextAsync(CannotBeOpened);
        await Expect(Heading(locked, "Items")).ToHaveCountAsync(0);
        await Expect(Heading(locked, "Visits")).ToHaveCountAsync(0);
        await Expect(locked.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);

        // And after the file is unlocked and the app started again, the old records are back
        await StopAppAsync();
        TemporaryHome.Unlock(file);
        await StartAppAsync();
        Assert.Equal(shownBefore, await ReadRecordsAsync(await OpenPageAsync(), item, visit));
        await AssertStoredAsync(file, item, visit);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAppAsync();
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
        _home.Dispose();
    }

    private static ILocator Content(IPage page)
    {
        return page.GetByRole(AriaRole.Main);
    }

    private static ILocator SaveButton(IPage page)
    {
        return page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Save sample item and visit", Exact = true });
    }

    private static ILocator Heading(IPage page, string name)
    {
        return page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = name, Exact = true });
    }

    private static async Task SaveSampleAsync(IPage page)
    {
        await SaveButton(page).ClickAsync();
        await Expect(Content(page)).ToContainTextAsync("Item: saved");
        await Expect(Content(page)).ToContainTextAsync("Visit: saved");
    }

    /// <summary>Waits until both lists show the stored records, and returns the text of the page.</summary>
    private static async Task<string> ReadRecordsAsync(IPage page, ItemView item, VisitView visit)
    {
        await Expect(Heading(page, "Items")).ToBeVisibleAsync();
        await Expect(Heading(page, "Visits")).ToBeVisibleAsync();
        await Expect(Content(page)).ToContainTextAsync(item.Name);

        // The odometer reading may be written with or without a separator, for example 12345 or 12,345.
        string digits = visit.OdometerReading.ToString(System.Globalization.CultureInfo.InvariantCulture);
        await Expect(Content(page)).ToContainTextAsync(new Regex(string.Join(@"[\s.,]?", digits.ToCharArray())));
        return await Content(page).InnerTextAsync();
    }

    /// <summary>Reads the file past the app, through the contracts of the modules: one item and one visit for it.</summary>
    private static async Task<(ItemView Item, VisitView Visit)> ReadStoredAsync(string file)
    {
        await using var state = new MotorcycleStateHost(file);
        await using var history = new HistoryHost(file);
        ItemView item = Assert.Single(Assert.IsType<ItemListResult.Read>(await state.ListAsync()).Items);
        VisitView visit = Assert.Single(Assert.IsType<VisitListResult.Read>(await history.ListAsync()).Visits);
        Assert.NotEmpty(visit.Jobs);
        Assert.All(visit.Jobs, job => Assert.Equal(item.Id, job.ItemId));
        return (item, visit);
    }

    private static async Task AssertStoredAsync(string file, ItemView item, VisitView visit)
    {
        await using var state = new MotorcycleStateHost(file);
        await using var history = new HistoryHost(file);
        Assert.Equal([item], Assert.IsType<ItemListResult.Read>(await state.ListAsync()).Items);
        await history.AssertStoredAsync(visit);
    }

    private static int CountOf(string part, string text)
    {
        return text.Split(part).Length - 1;
    }

    [GeneratedRegex(@"Item: not saved\.\s+\S")]
    private static partial Regex NotSavedWithReason();

    private async Task StartAppAsync()
    {
        _app = await RunningApp.StartAsync("Development", _home, _home.DataDirectory);
    }

    private async Task StopAppAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
            _app = null;
        }
    }

    /// <summary>
    /// Opens the trial page in a new tab, as a new visitor, and waits until it reacts to a click.
    /// The page is first sent as plain HTML; it is alive when the browser has confirmed the first render of Blazor Server.
    /// </summary>
    private async Task<IPage> OpenPageAsync()
    {
        Uri app = _app!.BaseAddress;
        IBrowserContext context = await _browser!.NewContextAsync();
        await context.RouteAsync("**/*", route =>
            new Uri(route.Request.Url).Authority == app.Authority ? route.ContinueAsync() : route.AbortAsync());
        IPage page = await context.NewPageAsync();

        var alive = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        page.WebSocket += (_, socket) => socket.FrameSent += (_, frame) =>
        {
            if (frame.Binary is { } sent && sent.AsSpan().IndexOf("OnRenderCompleted"u8) >= 0)
            {
                alive.TrySetResult();
            }
        };

        IResponse? response = await page.GotoAsync(new Uri(app, RunningApp.StorageCheckAddress).AbsoluteUri);
        Assert.True(response?.Status == 200, $"The page {RunningApp.StorageCheckAddress} answered {response?.Status}, not 200.");
        await alive.Task.WaitAsync(_interactiveLimit, TestContext.Current.CancellationToken);
        return page;
    }
}
