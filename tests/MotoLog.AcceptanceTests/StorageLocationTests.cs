using System.Net;
using Xunit;

namespace MotoLog.AcceptanceTests;

// AT-8, phase 4: the running app keeps its data outside the repository, and the trial page exists only in Development.
public sealed class StorageLocationTests : IDisposable
{
    private const string CannotBeOpened = "The data cannot be opened";
    private const string SaveButton = "Save sample item and visit";

    private readonly TemporaryHome _home = new();

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task StorageCheck_OutsideDevelopment_IsNotFound(string environment)
    {
        // Given a page that answers in Development; without this the test would pass when there is no page at all
        await using (RunningApp development = await RunningApp.StartAsync("Development", _home, _home.DataDirectory))
        {
            (HttpStatusCode inDevelopment, _) = await development.GetAsync(RunningApp.StorageCheckAddress);
            Assert.Equal(HttpStatusCode.OK, inDevelopment);
        }

        // When the same address is opened in another environment
        await using RunningApp app = await RunningApp.StartAsync(environment, _home, _home.DataDirectory);
        (HttpStatusCode status, string text) = await app.GetAsync(RunningApp.StorageCheckAddress);

        // Then it is not found, and nothing can be saved
        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.DoesNotContain(SaveButton, text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DefaultLocation_IsOutsideTheRepository()
    {
        // Given no setting for the data directory
        // When the app starts and the page is opened
        await using RunningApp app = await RunningApp.StartAsync("Development", _home, dataDirectory: null);
        (HttpStatusCode status, string text) = await app.GetAsync(RunningApp.StorageCheckAddress);

        // Then the file is in the MotoLog folder of the user's local application data
        Assert.Equal(HttpStatusCode.OK, status);
        string file = _home.FindDatabaseFile();
        Assert.Equal(Path.Combine(_home.LocalApplicationData, "MotoLog"), Path.GetDirectoryName(file));

        // And the page shows its full path
        Assert.Contains($"Database file: {file}", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Location_InsideTheRepository_IsRefused(bool relative)
    {
        // Given a data directory inside the repository, in a folder that git ignores and that does not exist
        string refused = Path.Combine(RunningApp.RepositoryRoot, "artifacts", $"refused-{Guid.NewGuid():N}");
        string setting = relative ? Path.GetRelativePath(RunningApp.WorkingDirectory, refused) : refused;
        try
        {
            // When the app starts and the page is opened
            await using RunningApp app = await RunningApp.StartAsync("Development", _home, setting);
            (HttpStatusCode status, string text) = await app.GetAsync(RunningApp.StorageCheckAddress);

            // Then the page says that the data cannot be opened, with a reason, and offers no save
            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Contains(CannotBeOpened, text, StringComparison.Ordinal);
            string reason = text[(text.IndexOf(CannotBeOpened, StringComparison.Ordinal) + CannotBeOpened.Length)..];
            Assert.True(reason.Any(char.IsLetter), "The data cannot be opened, but no reason is given.");
            Assert.DoesNotContain(SaveButton, text, StringComparison.Ordinal);

            // And nothing was created, neither there nor in another place
            Assert.False(Directory.Exists(refused), "The app created the refused folder.");
            Assert.Empty(Directory.GetFiles(_home.Path, "*.db", SearchOption.AllDirectories));
        }
        finally
        {
            if (Directory.Exists(refused))
            {
                Directory.Delete(refused, recursive: true);
            }
        }
    }

    public void Dispose()
    {
        _home.Dispose();
    }
}
