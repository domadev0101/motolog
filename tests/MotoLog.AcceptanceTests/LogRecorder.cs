using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Xunit;

namespace MotoLog.AcceptanceTests;

/// <summary>
/// Keeps the category and level of every log entry of a module host.
/// </summary>
internal sealed class LogRecorder : ILoggerProvider
{
    private readonly ConcurrentQueue<LogEntry> _entries = new();

    /// <summary>
    /// Asserts that the module itself logged a problem. Entries of EF Core do not count:
    /// they appear also when the module swallows the error.
    /// </summary>
    public void AssertModuleLoggedProblem(string module)
    {
        Assert.True(
            _entries.Any(entry => entry.Level >= LogLevel.Warning
                && entry.Category.StartsWith($"MotoLog.Modules.{module}", StringComparison.Ordinal)),
            $"{module} logged no warning or error about the failure.");
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new Logger(categoryName, _entries);
    }

    public void Dispose()
    {
    }

    private sealed record LogEntry(string Category, LogLevel Level);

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
