using Microsoft.Data.Sqlite;
using Xunit;

namespace MotoLog.AcceptanceTests;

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

    /// <summary>
    /// Writes the lock the way EF Core 10.0.16 does for SQLite: one row with Id 1 in the table __EFMigrationsLock.
    /// EF Core waits as long as the row is there.
    /// </summary>
    public Task LeaveMigrationLockAsync()
    {
        return ExecuteAsync(
            """
            CREATE TABLE "__EFMigrationsLock" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK___EFMigrationsLock" PRIMARY KEY,
                "Timestamp" TEXT NOT NULL
            );
            INSERT INTO "__EFMigrationsLock" ("Id", "Timestamp") VALUES (1, '2026-01-01 00:00:00+00:00');
            """);
    }

    /// <summary>Runs a command directly on the file, past the modules.</summary>
    public async Task ExecuteAsync(string sql)
    {
        await using SqliteConnection connection = await OpenAsync();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Reads the first column of a query directly from the file, past the modules.</summary>
    public async Task<IReadOnlyList<string>> QueryAsync(string sql)
    {
        await using SqliteConnection connection = await OpenAsync();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var values = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }

    public void Dispose()
    {
        _directory.Delete(recursive: true);
    }

    private async Task<SqliteConnection> OpenAsync()
    {
        string connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = FilePath,
            Pooling = false,
        }.ToString();
        var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        return connection;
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
