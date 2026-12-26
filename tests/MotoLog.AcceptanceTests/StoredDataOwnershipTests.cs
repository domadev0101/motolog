using MotoLog.Modules.History.Contracts;
using MotoLog.Modules.MotorcycleState.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

// AT-8, phase 3: the modules share one file, but each one creates and uses only its own tables (AR4),
// and none of them changes the file for the other.
public sealed class StoredDataOwnershipTests : IDisposable
{
    // EF Core 10.0.16 keeps its migration lock in this one table for the whole file; the name cannot be changed.
    // It is the only table without a module prefix (docs/plans/at-8/test-plan.md, T17).
    private const string MigrationLockTable = "__EFMigrationsLock";

    private readonly TemporaryDatabase _database = new();

    [Theory]
    [InlineData("MotorcycleState")]
    [InlineData("History")]
    public async Task Module_MapsOnlyItsOwnTables(string module)
    {
        // Given an empty file

        // When one module starts alone
        await StartAloneAsync(module);

        // Then every table has the prefix of the module; tables named sqlite_ belong to SQLite itself
        IReadOnlyList<string> tables = await _database.QueryAsync(
            """SELECT "name" FROM "sqlite_master" WHERE "type" IN ('table', 'view') AND "name" NOT LIKE 'sqlite\_%' ESCAPE '\' ORDER BY "name";""");
        string[] foreign =
        [
            .. tables.Where(table => table != MigrationLockTable && !table.StartsWith(module + "_", StringComparison.Ordinal)),
        ];
        Assert.True(foreign.Length == 0, $"{module} created tables that are not its own: {string.Join(", ", foreign)}.");

        // And at least one of them holds data, not only the list of migrations
        IReadOnlyList<string> migrationLists = await _database.QueryAsync(
            """SELECT m."name" FROM "sqlite_master" AS m JOIN pragma_table_info(m."name") AS c WHERE m."type" = 'table' AND c."name" = 'MigrationId';""");
        Assert.True(
            tables.Except(migrationLists).Any(table => table != MigrationLockTable),
            $"{module} created no table for its data, so this test has nothing to check.");

        // And the shared migration lock is given back, because a row left there would stop the other module
        if (tables.Contains(MigrationLockTable))
        {
            IReadOnlyList<string> locks = await _database.QueryAsync($"""SELECT CAST("Id" AS TEXT) FROM "{MigrationLockTable}";""");
            Assert.True(locks.Count == 0, $"{module} left the migration lock taken after its start.");
        }
    }

    [Theory]
    [InlineData("MotorcycleState")]
    [InlineData("History")]
    public async Task Module_WorksWithOnlyItsOwnTables(string module)
    {
        // Given a file in which only this module has created its tables
        // When the module saves and reads
        // Then both work, so no operation needs a table of another module
        if (module == "History")
        {
            await using var host = new HistoryHost(_database.FilePath);
            await host.StartReadyAsync();
            VisitView visit = await host.RecordSavedAsync(
                new DateOnly(2001, 3, 31),
                11_111,
                new JobView(Guid.Parse("aaaaaaaa-0000-4000-8000-000000000001"), JobKind.Replacement));
            await host.AssertStoredAsync(visit);
        }
        else
        {
            await using var host = new MotorcycleStateHost(_database.FilePath);
            await host.StartReadyAsync();
            ItemView item = await host.AddSavedAsync("Fake brake pads");
            var read = Assert.IsType<ItemListResult.Read>(await host.ListAsync());
            Assert.Equal([item], read.Items);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Startup_OfHistory_KeepsJournalModeDelete(bool fileMadeByMotorcycleState)
    {
        // Given no file, or a file made by MotorcycleState
        if (fileMadeByMotorcycleState)
        {
            await StartAloneAsync("MotorcycleState");
        }

        // When History starts
        await StartAloneAsync("History");

        // Then the file is not in WAL mode: that mode stays in the file and would break saving in both modules
        // after a lost write permission is given back
        Assert.Equal(["delete"], await _database.QueryAsync("PRAGMA journal_mode;"));
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private async Task StartAloneAsync(string module)
    {
        if (module == "History")
        {
            await using var history = new HistoryHost(_database.FilePath);
            await history.StartReadyAsync();
        }
        else
        {
            await using var motorcycleState = new MotorcycleStateHost(_database.FilePath);
            await motorcycleState.StartReadyAsync();
        }
    }
}
