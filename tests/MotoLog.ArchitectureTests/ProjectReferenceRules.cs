using System.Xml.Linq;
using Xunit;

namespace MotoLog.ArchitectureTests;

/// <summary>
/// AR7 on the project files: a forbidden ProjectReference that no type uses yet is invisible in the types,
/// so the csproj files under src are compared with the same table (<see cref="ModuleTable"/>).
/// </summary>
public sealed class ProjectReferenceRules
{
    private const string Reason = "AR7: only the dependencies in docs/domain/model-rules.md section 4 are allowed";

    /// <summary>Every project file under src, with the project name taken from the file name.</summary>
    private static IReadOnlyList<(string Name, string Path)> SourceProjects()
    {
        string root = FindRepositoryRoot();
        return
        [
            .. Directory.GetFiles(Path.Combine(root, "src"), "*.csproj", SearchOption.AllDirectories)
                .Select(path => (Path.GetFileNameWithoutExtension(path), path))
                .OrderBy(project => project.Item1, StringComparer.Ordinal),
        ];
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "MotoLog.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("MotoLog.slnx was not found above the test output folder.");
    }

    /// <summary>Maps a project name to its table name: MotoLog.Web is Web, MotoLog.Modules.X is X.</summary>
    private static string? ParticipantOf(string projectName)
    {
        const string modulePrefix = "MotoLog.Modules.";
        if (projectName == "MotoLog.Web")
        {
            return ModuleTable.Web;
        }

        return projectName.StartsWith(modulePrefix, StringComparison.Ordinal)
            ? projectName[modulePrefix.Length..]
            : null;
    }

    [Fact]
    public void AR7_EverySourceProjectIsInTheAllowedTableOrIsWeb()
    {
        IReadOnlyList<(string Name, string Path)> projects = SourceProjects();
        Assert.NotEmpty(projects);

        string[] unknown =
        [
            .. projects
                .Where(project => ParticipantOf(project.Name) is not { } participant
                    || !ModuleTable.Participants.Contains(participant))
                .Select(project => project.Name),
        ];

        Assert.True(
            unknown.Length == 0,
            $"{Reason}. Projects under src that are neither in the table nor Web: {string.Join(", ", unknown)}.");
    }

    [Fact]
    public void AR7_ProjectReferencesMatchTheAllowedTable()
    {
        IReadOnlyList<(string Name, string Path)> projects = SourceProjects();
        Assert.NotEmpty(projects);

        var violations = new List<string>();
        int referenceCount = 0;
        foreach ((string name, string path) in projects)
        {
            string? from = ParticipantOf(name);
            IEnumerable<string> references = XDocument.Load(path)
                .Descendants("ProjectReference")
                .Select(element => (string?)element.Attribute("Include"))
                .OfType<string>()
                .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')));

            foreach (string referencedProject in references)
            {
                referenceCount++;
                string? to = ParticipantOf(referencedProject);
                if (from is null || to is null || !ModuleTable.IsAllowed(from, to))
                {
                    violations.Add($"{name} -> {referencedProject}");
                }
            }
        }

        // The skeleton has references; a rule that read none would pass without checking anything.
        Assert.True(referenceCount > 0, "No ProjectReference was read from the csproj files under src.");
        Assert.True(
            violations.Count == 0,
            $"{Reason}. Forbidden project references: {string.Join("; ", violations)}.");
    }
}
