using Xunit;

namespace MotoLog.Web.Tests;

// Helper tests of the Coder: what counts as "inside a repository". The gate tests on the running app are T24 and T25.
public sealed class StorageLocationTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("motolog-location-").FullName;

    public enum GitEntry
    {
        Folder,
        File,
    }

    private string Repository => Path.Combine(_root, "repository");

    private string Outside => Path.Combine(_root, "outside");

    [Theory]
    [InlineData(GitEntry.Folder)]
    [InlineData(GitEntry.File)]
    public void Resolve_InsideRepository_IsRefused(GitEntry git)
    {
        CreateRepository(git);
        string existing = Directory.CreateDirectory(Path.Combine(Repository, "data")).FullName;
        string missing = Path.Combine(Repository, "not", "yet", "there");

        AssertRefused(StorageLocation.Resolve(Repository, _root));
        AssertRefused(StorageLocation.Resolve(existing, _root));
        AssertRefused(StorageLocation.Resolve(missing, _root));

        Assert.False(Directory.Exists(Path.Combine(Repository, "not")), "Finding the location created a folder.");
    }

    [Fact]
    public void Resolve_RelativePath_StartsAtTheBasePath()
    {
        CreateRepository(GitEntry.File);
        string app = Directory.CreateDirectory(Path.Combine(Repository, "src", "app")).FullName;

        AssertRefused(StorageLocation.Resolve("data", app));
        AssertRefused(StorageLocation.Resolve(Path.Combine("..", "..", "data"), app));
        AssertFoundIn(Outside, StorageLocation.Resolve(Path.Combine("..", "..", "..", "outside"), app));
    }

    [Fact]
    public void Resolve_MissingFolderOutsideRepository_IsFoundAndNotCreated()
    {
        CreateRepository(GitEntry.Folder);

        AssertFoundIn(Outside, StorageLocation.Resolve(Outside, _root));

        Assert.False(Directory.Exists(Outside), "Finding the location created the folder.");
    }

    [Theory]
    [InlineData("the data folder")]
    [InlineData("a folder above it")]
    [InlineData("a target that does not exist")]
    [InlineData("a relative target")]
    [InlineData("a link to a link")]
    [InlineData("the database file")]
    public void Resolve_LinkIntoRepository_IsRefused(string linked)
    {
        CreateRepository(GitEntry.File);
        Directory.CreateDirectory(Path.Combine(Repository, "data"));
        string link = Path.Combine(_root, "link");
        string setting = link;
        switch (linked)
        {
            case "the data folder":
                Directory.CreateSymbolicLink(link, Path.Combine(Repository, "data"));
                break;
            case "a folder above it":
                Directory.CreateSymbolicLink(link, Repository);
                setting = Path.Combine(link, "not", "yet", "there");
                break;
            case "a target that does not exist":
                Directory.CreateSymbolicLink(link, Path.Combine(Repository, "missing"));
                break;
            case "a relative target":
                Directory.CreateSymbolicLink(link, Path.Combine(".", "other", "..", "repository", "data"));
                break;
            case "a link to a link":
                Directory.CreateSymbolicLink(Path.Combine(_root, "second"), Repository);
                Directory.CreateSymbolicLink(link, Path.Combine("second", "data"));
                break;
            default:
                Directory.CreateDirectory(link);
                File.CreateSymbolicLink(Path.Combine(link, "motolog.db"), Path.Combine(Repository, "data", "hidden.db"));
                break;
        }

        AssertRefused(StorageLocation.Resolve(setting, _root));
    }

    [Fact]
    public void Resolve_LinkInsideRepositoryToOutside_IsRefused()
    {
        CreateRepository(GitEntry.Folder);
        Directory.CreateDirectory(Outside);
        string link = Path.Combine(Repository, "data");
        Directory.CreateSymbolicLink(link, Outside);

        AssertRefused(StorageLocation.Resolve(link, _root));
    }

    [Fact]
    public void Resolve_LinkToFolderOutsideRepository_KeepsTheGivenPath()
    {
        Directory.CreateDirectory(Outside);
        string link = Path.Combine(_root, "link");
        Directory.CreateSymbolicLink(link, Outside);

        AssertFoundIn(link, StorageLocation.Resolve(link, _root));
    }

    [Fact]
    public void Resolve_LoopOfLinks_IsRefused()
    {
        string first = Path.Combine(_root, "first");
        string second = Path.Combine(_root, "second");
        Directory.CreateSymbolicLink(first, second);
        Directory.CreateSymbolicLink(second, first);

        AssertRefused(StorageLocation.Resolve(first, _root));
    }

    public void Dispose()
    {
        Directory.Delete(_root, recursive: true);
    }

    private static void AssertRefused(StorageLocation location)
    {
        var refused = Assert.IsType<StorageLocation.Refused>(location);
        Assert.False(string.IsNullOrWhiteSpace(refused.Reason), "Refused, but no reason is given.");
    }

    private static void AssertFoundIn(string directory, StorageLocation location)
    {
        var found = Assert.IsType<StorageLocation.Found>(location);
        Assert.Equal(directory, Path.GetDirectoryName(found.DatabasePath));
    }

    private void CreateRepository(GitEntry git)
    {
        Directory.CreateDirectory(Repository);
        string entry = Path.Combine(Repository, ".git");
        if (git == GitEntry.Folder)
        {
            Directory.CreateDirectory(entry);
        }
        else
        {
            File.WriteAllText(entry, "gitdir: /fake/worktree\n");
        }
    }
}
