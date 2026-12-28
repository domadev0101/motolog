using MotoLog.Modules.History.Contracts;
using MotoLog.Modules.MotorcycleState.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

// AT-41, PD2: a stored column without a check of its value fails here, so nobody has to remember the check.
// The columns come from the database file, so a new one is covered without a change of this test.
public sealed class StoredColumnTests : IDisposable
{
    // EF Core 10.0.16 keeps its migration lock in this table; it holds no data of the module.
    private const string MigrationLockTable = "__EFMigrationsLock";

    // 16 bytes, because that many can also be read as an identifier without an error.
    private const string FakeBytes = "X'FA4EFA4EFA4EFA4EFA4EFA4EFA4EFA4E'";

    private readonly TemporaryDatabase _database = new();

    [Theory]
    [InlineData("History")]
    [InlineData("MotorcycleState")]
    public async Task EveryStoredColumn_WhenDamaged_IsNamedInLog(string module)
    {
        // Given a saved record, and every column in which the module keeps data
        await SaveRecordAsync(module);
        byte[] undamaged = await File.ReadAllBytesAsync(_database.FilePath, TestContext.Current.CancellationToken);
        IReadOnlyList<(string Table, string Column)> columns = await DataColumnsAsync(module);

        // When the list is read with bytes in one column at a time
        var problems = new List<string>();
        foreach ((string table, string column) in columns)
        {
            await File.WriteAllBytesAsync(_database.FilePath, undamaged, TestContext.Current.CancellationToken);
            string? problem = await ProblemWithDamagedColumnAsync(module, table, column);
            if (problem is not null)
            {
                problems.Add($"{table}.{column}: {problem}");
            }
        }

        // Then each one is "not read", and the log names that column
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, ["Columns without a working check:", .. problems]));
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private async Task SaveRecordAsync(string module)
    {
        if (module == "History")
        {
            await using var host = new HistoryHost(_database.FilePath);
            await host.StartReadyAsync();
            await host.RecordSavedAsync(
                new DateOnly(2001, 3, 31),
                11_111,
                new JobView(Guid.Parse("aaaaaaaa-0000-4000-8000-000000000001"), JobKind.Replacement));
        }
        else
        {
            await using var host = new MotorcycleStateHost(_database.FilePath);
            await host.StartReadyAsync();
            await host.AddSavedAsync("Fake brake pads");
        }
    }

    /// <summary>Starts the module, damages the column while it is running, and reads the list.</summary>
    private async Task<string?> ProblemWithDamagedColumnAsync(string module, string table, string column)
    {
        if (module == "History")
        {
            await using var host = new HistoryHost(_database.FilePath);
            await host.StartReadyAsync();
            await PlantBytesAsync(table, column);
            return await ProblemWithReadAsync(
                async () => await host.ListAsync() is VisitListResult.NotRead,
                host.LoggedProblems,
                $"{table}.{column}");
        }
        else
        {
            await using var host = new MotorcycleStateHost(_database.FilePath);
            await host.StartReadyAsync();
            await PlantBytesAsync(table, column);
            return await ProblemWithReadAsync(
                async () => await host.ListAsync() is ItemListResult.NotRead,
                host.LoggedProblems,
                $"{table}.{column}");
        }
    }

    private static async Task<string?> ProblemWithReadAsync(
        Func<Task<bool>> isNotRead,
        Func<IReadOnlyList<string>> loggedProblems,
        string place)
    {
        bool notRead;
        try
        {
            notRead = await isNotRead();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Collected, so that one run shows every column without a check.
            return $"the read ended with {exception.GetType().Name}: {exception.Message}";
        }

        if (!notRead)
        {
            return "the bytes were read as good data";
        }

        bool named = loggedProblems().Any(text => DamagedData.Names(text, place));
        return named ? null : "not read, but the log of the module does not name the column";
    }

    private async Task<IReadOnlyList<(string Table, string Column)>> DataColumnsAsync(string module)
    {
        IReadOnlyList<string> tables = await _database.QueryAsync(
            $"""
            SELECT "name" FROM "sqlite_master" AS m
            WHERE "type" = 'table' AND "name" NOT LIKE 'sqlite\_%' ESCAPE '\' AND "name" <> '{MigrationLockTable}'
                AND NOT EXISTS (SELECT 1 FROM pragma_table_info(m."name") AS c WHERE c."name" = 'MigrationId')
            ORDER BY "name";
            """);
        Assert.True(tables.Count > 0, $"{module} has no table for its data, so this test has nothing to check.");

        var columns = new List<(string Table, string Column)>();
        foreach (string table in tables)
        {
            IReadOnlyList<string> rows = await _database.QueryAsync($"""SELECT CAST(count(*) AS TEXT) FROM "{table}";""");
            Assert.True(rows[0] != "0", $"{table} has no row, so its columns are not checked. Save a record that fills it.");
            columns.AddRange((await _database.QueryAsync($"""SELECT "name" FROM pragma_table_info('{table}');"""))
                .Select(column => (table, column)));
        }

        return columns;
    }

    /// <summary>Puts bytes into the column and proves that SQLite holds them as bytes.</summary>
    private async Task PlantBytesAsync(string table, string column)
    {
        await _database.ExecuteAsync(
            $"""PRAGMA foreign_keys = OFF; UPDATE "{table}" SET "{column}" = {FakeBytes} WHERE rowid = (SELECT min(rowid) FROM "{table}");""");
        Assert.Equal(
            ["1"],
            await _database.QueryAsync($"""SELECT CAST(count(*) AS TEXT) FROM "{table}" WHERE "{column}" = {FakeBytes};"""));
    }
}
