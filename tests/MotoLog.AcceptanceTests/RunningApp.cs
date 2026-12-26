using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Xunit;

namespace MotoLog.AcceptanceTests;

/// <summary>
/// The built application in its own process, on a free port. A restart is a stopped process and a new one.
/// </summary>
internal sealed partial class RunningApp : IAsyncDisposable
{
    public const string StorageCheckAddress = "/dev/storage-check";

    // Two modules with 10 seconds each, and a margin for a slow machine.
    private static readonly TimeSpan _startLimit = TimeSpan.FromSeconds(2 * 10 + 25);

    private readonly ConcurrentQueue<string> _output = new();
    private readonly TaskCompletionSource<int> _port = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Process _process;

    private RunningApp(ProcessStartInfo startInfo)
    {
        _process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        _process.OutputDataReceived += (_, line) => Record(line.Data);
        _process.ErrorDataReceived += (_, line) => Record(line.Data);
        _process.Exited += (_, _) => _port.TrySetException(new InvalidOperationException("The app stopped during its start."));
    }

    public static string RepositoryRoot { get; } = FindRepositoryRoot();

    /// <summary>The folder in which the app runs, as with "dotnet run".</summary>
    public static string WorkingDirectory { get; } = Path.Combine(RepositoryRoot, "src", "MotoLog.Web");

    /// <summary>The app is called by this name, because AllowedHosts refuses 127.0.0.1.</summary>
    public Uri BaseAddress { get; private set; } = new("http://localhost");

    /// <summary>
    /// Starts the app and waits until it listens. Without a data directory the app uses its default,
    /// inside the temporary home; the home of the user is never used.
    /// </summary>
    public static async Task<RunningApp> StartAsync(string environment, TemporaryHome home, string? dataDirectory)
    {
        // The test output folder is artifacts/bin/MotoLog.AcceptanceTests/debug; the app is built next to it.
        var output = new DirectoryInfo(AppContext.BaseDirectory);
        string appPath = Path.Combine(output.Parent!.Parent!.FullName, "MotoLog.Web", output.Name, "MotoLog.Web.dll");
        Assert.True(File.Exists(appPath), $"The app is not built: {appPath}.");

        var startInfo = new ProcessStartInfo("dotnet")
        {
            ArgumentList = { appPath },
            WorkingDirectory = WorkingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        startInfo.Environment.Remove("DOTNET_ENVIRONMENT");
        startInfo.Environment.Remove("Storage__DataDirectory");
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = environment;
        startInfo.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        startInfo.Environment["Logging__LogLevel__Microsoft.Hosting.Lifetime"] = "Information";
        startInfo.Environment["HOME"] = home.Path;
        startInfo.Environment["XDG_DATA_HOME"] = home.LocalApplicationData;
        if (dataDirectory is not null)
        {
            startInfo.Environment["Storage__DataDirectory"] = dataDirectory;
        }

        var app = new RunningApp(startInfo);
        try
        {
            app._process.Start();
            app._process.BeginOutputReadLine();
            app._process.BeginErrorReadLine();
            int port = await app._port.Task.WaitAsync(_startLimit, TestContext.Current.CancellationToken);
            app.BaseAddress = new Uri($"http://localhost:{port}");
            return app;
        }
        catch (Exception problem) when (problem is InvalidOperationException or TimeoutException)
        {
            await app.DisposeAsync();
            throw new InvalidOperationException(
                $"The app did not start: {problem.Message}{Environment.NewLine}{string.Join(Environment.NewLine, app._output)}",
                problem);
        }
    }

    /// <summary>Opens an address without a browser and returns the status and the text a person would read.</summary>
    public async Task<(HttpStatusCode Status, string Text)> GetAsync(string address)
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using var handler = new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false };
        using var client = new HttpClient(handler) { BaseAddress = BaseAddress };
        using HttpResponseMessage response = await client.GetAsync(address, cancellationToken);
        string html = await response.Content.ReadAsStringAsync(cancellationToken);
        using AngleSharp.Html.Dom.IHtmlDocument document = new HtmlParser().ParseDocument(html);
        string text = document.QuerySelector("main")?.TextContent ?? string.Empty;
        return (response.StatusCode, Whitespace().Replace(text, " ").Trim());
    }

    /// <summary>
    /// Says whether the module itself logged a warning or an error before the app began to listen.
    /// Entries of EF Core do not count, as in <see cref="LogRecorder"/>.
    /// </summary>
    public bool ModuleLoggedProblem(string module)
    {
        string[] levels = ["warn", "fail", "crit"];
        return _output.Any(line =>
            levels.Any(level => line.StartsWith($"{level}: MotoLog.Modules.{module}.", StringComparison.Ordinal)));
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync(CancellationToken.None);
        }
        catch (InvalidOperationException)
        {
            // The process never started, so there is nothing to stop.
        }

        _process.Dispose();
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

    [GeneratedRegex(@"Now listening on: http://127\.0\.0\.1:(\d+)")]
    private static partial Regex ListeningLine();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    private void Record(string? line)
    {
        if (line is null)
        {
            return;
        }

        _output.Enqueue(line);
        Match match = ListeningLine().Match(line);
        if (match.Success)
        {
            _port.TrySetResult(int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}

/// <summary>
/// A temporary home folder for the app, with the folders where it can keep its data. Removed at the end.
/// </summary>
internal sealed class TemporaryHome : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("motolog-home-");

    public TemporaryHome()
    {
        Directory.CreateDirectory(LocalApplicationData);
        Directory.CreateDirectory(DataDirectory);
    }

    public string Path => _directory.FullName;

    /// <summary>The user's local application data, where the app keeps its data by default.</summary>
    public string LocalApplicationData => System.IO.Path.Combine(Path, "local-data");

    /// <summary>A folder to give to the app as its setting.</summary>
    public string DataDirectory => System.IO.Path.Combine(Path, "chosen-data");

    /// <summary>The one database file the app made in this home; the test stops when there is none.</summary>
    public string FindDatabaseFile()
    {
        string[] files = Directory.GetFiles(Path, "*.db", SearchOption.AllDirectories);
        Assert.True(files.Length == 1, $"Expected one database file in the temporary home, found {files.Length}.");
        return files[0];
    }

    /// <summary>Takes away write permission, and fails the test when the system ignores that (for example for root).</summary>
    public static void Lock(string file)
    {
        SetMode(file, UnixFileMode.UserRead);

        bool stillWritable;
        try
        {
            using FileStream stream = File.Open(file, FileMode.Open, FileAccess.Write);
            stillWritable = true;
        }
        catch (UnauthorizedAccessException)
        {
            stillWritable = false;
        }

        Assert.False(
            stillWritable,
            "The file is still writable without write permission. Run the tests as a normal user, not as root.");
    }

    public static void Unlock(string file)
    {
        SetMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    public void Dispose()
    {
        _directory.Delete(recursive: true);
    }

    private static void SetMode(string file, UnixFileMode mode)
    {
        if (OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("These tests lock the file with Unix file permissions.");
        }

        File.SetUnixFileMode(file, mode);
    }
}
