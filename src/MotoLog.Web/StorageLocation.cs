namespace MotoLog.Web;

/// <summary>
/// Where the database file is: found, or refused with a reason. Finding it creates nothing.
/// </summary>
internal abstract record StorageLocation
{
    public const string SettingName = "Storage:DataDirectory";

    private const string DefaultFolderName = "MotoLog";
    private const string DatabaseFileName = "motolog.db";

    // The same limit as in Linux; more links than this are taken for a loop.
    private const int MaxLinks = 40;

    private StorageLocation()
    {
    }

    /// <summary>The full path of the database file. Its folder may not exist yet.</summary>
    public sealed record Found(string DatabasePath) : StorageLocation;

    /// <summary>The data cannot be kept there.</summary>
    public sealed record Refused(string Reason) : StorageLocation;

    /// <summary>
    /// Turns the setting, or the default when it is empty, into a location. A relative setting starts at the base path.
    /// </summary>
    public static StorageLocation Resolve(string? setting, string basePath)
    {
        string directory;
        if (string.IsNullOrWhiteSpace(setting))
        {
            // Without the check that the folder exists: a new account may not have it yet.
            string localData = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            if (localData.Length == 0)
            {
                return new Refused($"No folder for the data was found. Choose one in the setting {SettingName}.");
            }

            directory = Path.Combine(localData, DefaultFolderName);
        }
        else
        {
            directory = Path.GetFullPath(setting, basePath);
        }

        string databasePath = Path.Combine(directory, DatabaseFileName);
        string? realPath = FollowLinks(databasePath);
        if (realPath is null)
        {
            return new Refused(
                $"The links in the path of the data folder have no end. Choose another folder in the setting {SettingName}.");
        }

        if (IsInRepository(databasePath) || IsInRepository(realPath))
        {
            return new Refused(
                $"The data folder is inside a git repository. Choose a folder outside it in the setting {SettingName}.");
        }

        return new Found(databasePath);
    }

    /// <summary>
    /// Looks for ".git" in every folder above the file. It is a folder in a normal clone and a file in a worktree.
    /// Folders that do not exist yet have none, so the search goes on above them.
    /// </summary>
    private static bool IsInRepository(string filePath)
    {
        for (string? directory = Path.GetDirectoryName(filePath);
            directory is not null;
            directory = Path.GetDirectoryName(directory))
        {
            if (Path.Exists(Path.Combine(directory, ".git")))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The path with every symbolic link replaced by its target, or null when the links have no end.
    /// The ready-made methods follow only the last part of a path and fail when it does not exist.
    /// </summary>
    private static string? FollowLinks(string fullPath)
    {
        string current = Path.GetPathRoot(fullPath) ?? string.Empty;
        var remaining = new Stack<string>();
        PushParts(remaining, fullPath[current.Length..]);

        int links = 0;
        while (remaining.TryPop(out string? part))
        {
            if (part == ".")
            {
                continue;
            }

            if (part == "..")
            {
                current = Path.GetDirectoryName(current) ?? current;
                continue;
            }

            string next = Path.Combine(current, part);
            if (new FileInfo(next).LinkTarget is not { } target)
            {
                current = next;
                continue;
            }

            links++;
            if (links > MaxLinks)
            {
                return null;
            }

            // A relative target starts at the folder of the link, which is still the current one.
            string targetRoot = Path.GetPathRoot(target) ?? string.Empty;
            if (targetRoot.Length > 0)
            {
                current = targetRoot;
            }

            PushParts(remaining, target[targetRoot.Length..]);
        }

        return current;
    }

    private static void PushParts(Stack<string> remaining, string path)
    {
        string[] parts = path.Split(
            [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
            StringSplitOptions.RemoveEmptyEntries);
        foreach (string part in parts.Reverse())
        {
            remaining.Push(part);
        }
    }
}
