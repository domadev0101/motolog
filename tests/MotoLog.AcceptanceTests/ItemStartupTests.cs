using System.Text;
using Microsoft.Data.Sqlite;
using MotoLog.Modules.MotorcycleState.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

// AT-8, phase 2: when the data of MotorcycleState cannot be opened or written, start-up says so and changes nothing.
public sealed class ItemStartupTests : IDisposable
{
    // The accepted limit is 10 seconds per module; 2 more are for a slow machine.
    private static readonly TimeSpan _startLimit = TimeSpan.FromSeconds(10 + 2);

    private readonly TemporaryDatabase _database = new();

    [Fact]
    public async Task Startup_WhenFileIsReadOnly_IsNotReady()
    {
        // Given a complete database that lost its write permission
        await using (var before = new MotorcycleStateHost(_database.FilePath))
        {
            await before.StartReadyAsync();
        }

        _database.Lock();

        // When the module starts
        await using var host = new MotorcycleStateHost(_database.FilePath);
        StorageStartResult result = await host.StartAsync();

        // Then it is not ready, although the file can be read
        AssertNotReady(result, host);
    }

    [Fact]
    public async Task Startup_WhenFileIsNotADatabase_IsNotReady()
    {
        // Given a file with other content
        byte[] content = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("Fake notes, not a database.\n", 400)));
        await File.WriteAllBytesAsync(_database.FilePath, content, TestContext.Current.CancellationToken);

        // When the module starts
        await using var host = new MotorcycleStateHost(_database.FilePath);
        StorageStartResult result = await host.StartAsync();

        // Then it is not ready, and the file is still there, unchanged
        AssertNotReady(result, host);
        Assert.True(File.Exists(_database.FilePath), "Start-up deleted the file.");
        byte[] afterStart = await File.ReadAllBytesAsync(_database.FilePath, TestContext.Current.CancellationToken);
        Assert.True(content.AsSpan().SequenceEqual(afterStart), "Start-up changed or replaced the file.");
    }

    [Fact]
    public async Task Startup_WhenMigrationLockIsLeft_IsNotReady()
    {
        // Given a file whose first update was interrupted: no tables yet, but the lock is still taken
        await LeaveMigrationLockAsync();

        // When the module starts
        await using var host = new MotorcycleStateHost(_database.FilePath);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Task<StorageStartResult> start = Task.Run(host.StartAsync, cancellationToken);
        Task finished = await Task.WhenAny(start, Task.Delay(_startLimit, cancellationToken));

        // Then it gives up within the limit and is not ready
        Assert.True(finished == start, $"Start-up did not end within {_startLimit.TotalSeconds} seconds.");
        AssertNotReady(await start, host);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static void AssertNotReady(StorageStartResult result, MotorcycleStateHost host)
    {
        var notReady = Assert.IsType<StorageStartResult.NotReady>(result);
        Assert.False(string.IsNullOrWhiteSpace(notReady.Reason), "Not ready, but no reason is given.");
        host.AssertModuleLoggedProblem();
    }

    /// <summary>
    /// Writes the lock the way EF Core 10.0.16 does for SQLite: one row with Id 1 in the table __EFMigrationsLock.
    /// EF Core waits as long as the row is there.
    /// </summary>
    private async Task LeaveMigrationLockAsync()
    {
        string connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = _database.FilePath,
            Pooling = false,
        }.ToString();
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            """
            CREATE TABLE "__EFMigrationsLock" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK___EFMigrationsLock" PRIMARY KEY,
                "Timestamp" TEXT NOT NULL
            );
            INSERT INTO "__EFMigrationsLock" ("Id", "Timestamp") VALUES (1, '2026-01-01 00:00:00+00:00');
            """;
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
