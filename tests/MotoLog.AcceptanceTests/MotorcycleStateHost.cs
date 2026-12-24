using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MotoLog.Modules.MotorcycleState.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

/// <summary>
/// The MotorcycleState module as Web runs it, reached only through its contract.
/// A restart is a disposed host and a new one on the same file.
/// </summary>
internal sealed class MotorcycleStateHost : IAsyncDisposable
{
    private readonly LogRecorder _log = new();
    private readonly ServiceProvider _services;

    public MotorcycleStateHost(string databasePath)
    {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(_log));
        services.AddMotorcycleState(databasePath);
        _services = services.BuildServiceProvider(validateScopes: true);
    }

    public Task<StorageStartResult> StartAsync()
    {
        return _services.StartMotorcycleStateAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Starts the module as a step before the tested behaviour; the test stops here when it is not ready.</summary>
    public async Task StartReadyAsync()
    {
        Assert.IsType<StorageStartResult.Ready>(await StartAsync());
    }

    public async Task<ItemSaveResult> AddAsync(string name)
    {
        await using AsyncServiceScope scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IItemList>()
            .AddAsync(name, TestContext.Current.CancellationToken);
    }

    /// <summary>Adds an item that has to be saved and returns it as it should be read back.</summary>
    public async Task<ItemView> AddSavedAsync(string name)
    {
        var saved = Assert.IsType<ItemSaveResult.Saved>(await AddAsync(name));
        return new ItemView(saved.ItemId, name);
    }

    public async Task<ItemListResult> ListAsync()
    {
        await using AsyncServiceScope scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IItemList>()
            .ListAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Asserts that the module itself logged a problem. Entries of EF Core do not count:
    /// they appear also when the module swallows the error.
    /// </summary>
    public void AssertModuleLoggedProblem()
    {
        Assert.True(
            _log.Entries.Any(entry => entry.Level >= LogLevel.Warning
                && entry.Category.StartsWith("MotoLog.Modules.MotorcycleState", StringComparison.Ordinal)),
            "MotorcycleState logged no warning or error about the failure.");
    }

    public ValueTask DisposeAsync()
    {
        return _services.DisposeAsync();
    }

    private sealed record LogEntry(string Category, LogLevel Level);

    private sealed class LogRecorder : ILoggerProvider
    {
        public ConcurrentQueue<LogEntry> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName)
        {
            return new Logger(categoryName, Entries);
        }

        public void Dispose()
        {
        }

        private sealed class Logger(string category, ConcurrentQueue<LogEntry> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                entries.Enqueue(new LogEntry(category, logLevel));
            }
        }
    }
}

/// <summary>
/// A path for a database file in its own temporary folder, removed at the end.
/// </summary>
internal sealed class TemporaryDatabase : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("motolog-acceptance-");

    public string FilePath => Path.Combine(_directory.FullName, "motolog.db");

    /// <summary>Takes away write permission, and fails the test when the system ignores that (for example for root).</summary>
    public void Lock()
    {
        SetMode(UnixFileMode.UserRead);

        bool stillWritable;
        try
        {
            using FileStream stream = File.Open(FilePath, FileMode.Open, FileAccess.Write);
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

    public void Unlock()
    {
        SetMode(UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    public void Dispose()
    {
        _directory.Delete(recursive: true);
    }

    private void SetMode(UnixFileMode mode)
    {
        if (OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("These tests lock the file with Unix file permissions.");
        }

        File.SetUnixFileMode(FilePath, mode);
    }
}
