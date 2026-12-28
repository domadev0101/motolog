using System.Text.RegularExpressions;
using MotoLog.Modules.History.Contracts;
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

    [Fact]
    public async Task EveryStoredColumn_WhenDamaged_IsNamedInLog()
    {
        // Given a saved visit, and every column in which the module keeps data
        await using (var host = new HistoryHost(_database.FilePath))
        {
            await host.StartReadyAsync();
            await host.RecordSavedAsync(
                new DateOnly(2001, 3, 31),
                11_111,
                new JobView(Guid.Parse("aaaaaaaa-0000-4000-8000-000000000001"), JobKind.Replacement));
        }

        byte[] undamaged = await File.ReadAllBytesAsync(_database.FilePath, TestContext.Current.CancellationToken);
        IReadOnlyList<(string Table, string Column)> columns = await DataColumnsAsync();

        // When the list is read with bytes in one column at a time
        var problems = new List<string>();
        foreach ((string table, string column) in columns)
        {
            await File.WriteAllBytesAsync(_database.FilePath, undamaged, TestContext.Current.CancellationToken);
            await using var host = new HistoryHost(_database.FilePath);
            await host.StartReadyAsync();
            await PlantBytesAsync(table, column);
            string? problem = await ProblemWithReadAsync(host, $"{table}.{column}");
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

    private static async Task<string?> ProblemWithReadAsync(HistoryHost host, string place)
    {
        VisitListResult result;
        try
        {
            result = await host.ListAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Collected, so that one run shows every column without a check.
            return $"the read ended with {exception.GetType().Name}: {exception.Message}";
        }

        if (result is not VisitListResult.NotRead)
        {
            return "the bytes were read as good data";
        }

        bool named = host.LoggedProblems()
            .Any(text => Regex.IsMatch(text, $@"(?<!\w){Regex.Escape(place)}(?!\w)", RegexOptions.CultureInvariant));
        return named ? null : "not read, but the log of History does not name the column";
    }

    private async Task<IReadOnlyList<(string Table, string Column)>> DataColumnsAsync()
    {
        IReadOnlyList<string> tables = await _database.QueryAsync(
            $"""
            SELECT "name" FROM "sqlite_master" AS m
            WHERE "type" = 'table' AND "name" NOT LIKE 'sqlite\_%' ESCAPE '\' AND "name" <> '{MigrationLockTable}'
                AND NOT EXISTS (SELECT 1 FROM pragma_table_info(m."name") AS c WHERE c."name" = 'MigrationId')
            ORDER BY "name";
            """);
        Assert.True(tables.Count > 0, "History has no table for its data, so this test has nothing to check.");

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
