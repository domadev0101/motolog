using System.Net;
using MotoLog.Modules.History.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

// AT-8, code review C1: when only a part of the start fails, the running app still starts and says why.
public sealed class StorageStartUpTests : IDisposable
{
    private const string CannotBeOpened = "The data cannot be opened";
    private const string SaveButton = "Save sample item and visit";
    private const string FileInTheWay = "a file is in the way";
    private const string NoWritePermission = "no write permission";

    private readonly TemporaryHome _home = new();
    private readonly TemporaryDatabase _database = new();

    [Fact]
    public async Task Startup_WhenOnlyHistoryFails_ShowsCannotBeOpened()
    {
        // Given a file with the tables of History only, which can be read but refuse every new row
        await using (var before = new HistoryHost(_database.FilePath))
        {
            await before.StartReadyAsync();
            await before.RecordSavedAsync(
                new DateOnly(2001, 3, 31),
                11_111,
                new JobView(Guid.Parse("aaaaaaaa-0000-4000-8000-000000000001"), JobKind.Check));
        }

        await RefuseNewRowsOfHistoryAsync();
        Assert.Empty(await TablesOfAsync("MotorcycleState"));

        // When the app starts on this file and the page is opened
        string dataDirectory = Path.GetDirectoryName(_database.FilePath)!;
        await using RunningApp app = await RunningApp.StartAsync("Development", _home, dataDirectory);
        (HttpStatusCode status, string text) = await app.GetAsync(RunningApp.StorageCheckAddress);

        // Then MotorcycleState did start in this run, and only History failed; otherwise this is another case
        Assert.True(
            (await TablesOfAsync("MotorcycleState")).Count > 0,
            "MotorcycleState did not create its tables, so it was not started.");
        Assert.True(app.ModuleLoggedProblem("History"), "History logged no problem, so it did not fail.");
        Assert.False(app.ModuleLoggedProblem("MotorcycleState"), "MotorcycleState failed too, not only History.");

        // And the page says that the data cannot be opened, with a reason, and shows no lists and no button
        AssertCannotBeOpened(status, text);
    }

    [Theory]
    [InlineData(FileInTheWay)]
    [InlineData(NoWritePermission)]
    public async Task Startup_WhenDataFolderCannotBeCreated_ShowsCannotBeOpened(string obstacle)
    {
        // Given a data folder that does not exist and cannot be created
        string parent = Path.Combine(_home.Path, "fake-parent");
        if (obstacle == FileInTheWay)
        {
            await File.WriteAllTextAsync(parent, "Fake notes, not a folder.", TestContext.Current.CancellationToken);
        }
        else
        {
            CreateFolderWithoutWritePermission(parent);
        }

        string dataDirectory = Path.Combine(parent, "data");

        // When the app starts and the page is opened
        await using RunningApp app = await RunningApp.StartAsync("Development", _home, dataDirectory);
        (HttpStatusCode status, string text) = await app.GetAsync(RunningApp.StorageCheckAddress);

        // Then the app runs, and the page says that the data cannot be opened, with a reason
        AssertCannotBeOpened(status, text);

        // And the data is not kept in another place instead
        Assert.False(Directory.Exists(dataDirectory), "The data folder was created, so this test has nothing to check.");
        Assert.Empty(Directory.GetFiles(_home.Path, "*.db", SearchOption.AllDirectories));
    }

    public void Dispose()
    {
        _database.Dispose();
        _home.Dispose();
    }

    private static void AssertCannotBeOpened(HttpStatusCode status, string text)
    {
        Assert.Equal(HttpStatusCode.OK, status);

        int message = text.IndexOf(CannotBeOpened, StringComparison.Ordinal);
        Assert.True(message >= 0, $"The page does not say \"{CannotBeOpened}\". It says: {text}");
        string reason = text[(message + CannotBeOpened.Length)..];
        Assert.True(reason.Any(char.IsLetter), "The data cannot be opened, but no reason is given.");

        // The headings of the lists are there also when a list is empty.
        Assert.DoesNotContain("Items", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Visits", text, StringComparison.Ordinal);
        Assert.DoesNotContain(SaveButton, text, StringComparison.Ordinal);
    }

    /// <summary>Makes the folder, and fails the test when the system ignores the missing permission (for example for root).</summary>
    private static void CreateFolderWithoutWritePermission(string folder)
    {
        if (OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("This test locks the folder with Unix file permissions.");
        }

        Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        string probe = Path.Combine(folder, "probe");
        bool stillWritable;
        try
        {
            Directory.CreateDirectory(probe);
            Directory.Delete(probe);
            stillWritable = true;
        }
        catch (UnauthorizedAccessException)
        {
            stillWritable = false;
        }

        Assert.False(
            stillWritable,
            "The folder is still writable without write permission. Run the tests as a normal user, not as root.");
    }

    private Task<IReadOnlyList<string>> TablesOfAsync(string module)
    {
        return _database.QueryAsync(
            $"""SELECT "name" FROM "sqlite_master" WHERE "type" = 'table' AND "name" LIKE '{module}\_%' ESCAPE '\';""");
    }

    private async Task RefuseNewRowsOfHistoryAsync()
    {
        IReadOnlyList<string> tables = await TablesOfAsync("History");
        Assert.True(tables.Count > 0, "History has no table, so nothing can be refused.");
        foreach (string table in tables)
        {
            await _database.ExecuteAsync(
                $"""
                CREATE TRIGGER "Refuse_{table}" BEFORE INSERT ON "{table}"
                BEGIN
                    SELECT RAISE(ABORT, 'Fake failure of History');
                END;
                """);
        }
    }
}
