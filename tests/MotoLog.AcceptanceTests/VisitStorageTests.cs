using System.Globalization;
using MotoLog.Modules.History.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

// AT-8, phase 3: a visit with its jobs survives a restart, and a failure is never shown as saved or as an empty list.
public sealed class VisitStorageTests : IDisposable
{
    private static readonly Guid _fakePads = Guid.Parse("cccccccc-0000-4000-8000-000000000003");
    private static readonly Guid _fakeFluid = Guid.Parse("aaaaaaaa-0000-4000-8000-000000000001");
    private static readonly Guid _fakeChain = Guid.Parse("bbbbbbbb-0000-4000-8000-000000000002");

    private readonly TemporaryDatabase _database = new();

    [Fact]
    public async Task Visit_SavedThenReopened_IsUnchanged()
    {
        // Given two saved visits, with jobs sorted neither by item nor by kind, and one item both checked and replaced
        VisitView spring;
        VisitView autumn;
        await using (var before = new HistoryHost(_database.FilePath))
        {
            await before.StartReadyAsync();
            spring = await before.RecordSavedAsync(
                new DateOnly(2001, 3, 31),
                11_111,
                new JobView(_fakePads, JobKind.Replacement),
                new JobView(_fakeFluid, JobKind.Check),
                new JobView(_fakeChain, JobKind.Replacement));
            autumn = await before.RecordSavedAsync(
                new DateOnly(2001, 10, 1),
                12_345,
                new JobView(_fakePads, JobKind.Check),
                new JobView(_fakePads, JobKind.Replacement));
        }

        // When the module is started again on the same file
        await using var after = new HistoryHost(_database.FilePath);
        await after.StartReadyAsync();

        // Then both visits have the same identifier, date, odometer reading and jobs, in the same order
        await after.AssertStoredAsync(spring, autumn);
        Assert.NotEqual(spring.Id, autumn.Id);
    }

    [Fact]
    public async Task Visit_WhenSecondJobFails_StoresNothing()
    {
        // Given a saved visit, and a database that refuses every row about the fake chain
        await using var host = new HistoryHost(_database.FilePath);
        await host.StartReadyAsync();
        VisitView earlier = await host.RecordSavedAsync(
            new DateOnly(2001, 3, 31),
            11_111,
            new JobView(_fakePads, JobKind.Check));
        await RefuseRowsAboutAsync(_fakeChain);

        // When a visit is recorded whose second job is about the fake chain
        VisitSaveResult result = await host.RecordAsync(
            new DateOnly(2001, 10, 1),
            12_345,
            new JobView(_fakePads, JobKind.Replacement),
            new JobView(_fakeChain, JobKind.Replacement));

        // Then it is not saved, with a reason, and no part of it is in the list
        var notSaved = Assert.IsType<VisitSaveResult.NotSaved>(result);
        Assert.False(string.IsNullOrWhiteSpace(notSaved.Reason), "Not saved, but no reason is given.");
        await host.AssertStoredAsync(earlier);
    }

    [Fact]
    public async Task Visit_WhenFileIsReadOnly_IsNotSaved()
    {
        // Given a saved visit and a file that lost its write permission
        await using var host = new HistoryHost(_database.FilePath);
        await host.StartReadyAsync();
        VisitView first = await host.RecordSavedAsync(
            new DateOnly(2001, 3, 31),
            11_111,
            new JobView(_fakePads, JobKind.Replacement));
        _database.Lock();

        // When another visit is recorded
        VisitSaveResult result = await host.RecordAsync(
            new DateOnly(2001, 6, 1),
            11_999,
            new JobView(_fakeFluid, JobKind.Check));

        // Then it is not saved, with a reason, and it is not in the list
        var notSaved = Assert.IsType<VisitSaveResult.NotSaved>(result);
        Assert.False(string.IsNullOrWhiteSpace(notSaved.Reason), "Not saved, but no reason is given.");
        host.AssertModuleLoggedProblem();
        await host.AssertStoredAsync(first);

        // And the next save works after the permission is back
        _database.Unlock();
        VisitView second = await host.RecordSavedAsync(
            new DateOnly(2001, 10, 1),
            12_345,
            new JobView(_fakeChain, JobKind.Check));
        await host.AssertStoredAsync(first, second);
    }

    [Fact]
    public async Task Visit_WhenFileIsDamagedAfterStart_IsNotRead()
    {
        // Given a saved visit and a file damaged while the module is running
        await using var host = new HistoryHost(_database.FilePath);
        await host.StartReadyAsync();
        await host.RecordSavedAsync(new DateOnly(2001, 3, 31), 11_111, new JobView(_fakePads, JobKind.Replacement));
        byte[] damaged = new byte[new FileInfo(_database.FilePath).Length];
        Array.Fill(damaged, (byte)0xA5);
        await File.WriteAllBytesAsync(_database.FilePath, damaged, TestContext.Current.CancellationToken);

        // When the visits are read
        VisitListResult result = await host.ListAsync();

        // Then the answer is "not read" with a reason, not an empty list
        var notRead = Assert.IsType<VisitListResult.NotRead>(result);
        Assert.False(string.IsNullOrWhiteSpace(notRead.Reason), "Not read, but no reason is given.");
        host.AssertModuleLoggedProblem();
    }

    [Fact]
    public async Task Visit_WithoutJob_IsRefused()
    {
        // Given a saved visit
        await using var host = new HistoryHost(_database.FilePath);
        await host.StartReadyAsync();
        VisitView earlier = await host.RecordSavedAsync(
            new DateOnly(2001, 3, 31),
            11_111,
            new JobView(_fakePads, JobKind.Replacement));

        // When a visit without a job is recorded
        VisitSaveResult result = await host.RecordAsync(new DateOnly(2001, 10, 1), 12_345);

        // Then it is refused, with a reason, and it is not in the list
        var refused = Assert.IsType<VisitSaveResult.Refused>(result);
        Assert.False(string.IsNullOrWhiteSpace(refused.Reason), "Refused, but no reason is given.");
        await host.AssertStoredAsync(earlier);
    }

    // AT-41, T7: every kind the app writes can be read back, also a kind added later.
    [Theory]
    [MemberData(nameof(AllKinds))]
    public async Task EveryKind_SavedThenReopened_IsUnchanged(JobKind kind)
    {
        // Given a saved visit with a job of this kind
        VisitView saved;
        await using (var before = new HistoryHost(_database.FilePath))
        {
            await before.StartReadyAsync();
            saved = await before.RecordSavedAsync(new DateOnly(2001, 3, 31), 11_111, new JobView(_fakePads, kind));
        }

        // When the module is started again on the same file
        await using var after = new HistoryHost(_database.FilePath);
        await after.StartReadyAsync();

        // Then the visit is read back unchanged
        await after.AssertStoredAsync(saved);
    }

    // AT-41, T8: the limits of the date and of the odometer reading are good data, and so is a negative reading (PD4).
    [Theory]
    [InlineData("2001-03-31", -1)]
    [InlineData("2001-03-31", int.MinValue)]
    [InlineData("2001-03-31", int.MaxValue)]
    [InlineData("0001-01-01", 11_111)]
    [InlineData("9999-12-31", 11_111)]
    public async Task ExtremeValues_SavedThenReopened_AreUnchanged(string date, int odometerReading)
    {
        // Given a saved visit with a value at the limit
        VisitView saved;
        await using (var before = new HistoryHost(_database.FilePath))
        {
            await before.StartReadyAsync();
            saved = await before.RecordSavedAsync(
                DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                odometerReading,
                new JobView(_fakePads, JobKind.Check));
        }

        // When the module is started again on the same file
        await using var after = new HistoryHost(_database.FilePath);
        await after.StartReadyAsync();

        // Then the visit is read back unchanged
        await after.AssertStoredAsync(saved);
    }

    public static TheoryData<JobKind> AllKinds()
    {
        return [.. Enum.GetValues<JobKind>()];
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    /// <summary>
    /// Makes the database refuse every row that holds this identifier as text, whatever the tables of the module look like.
    /// If the module keeps identifiers in another form, nothing is refused, and the test fails because the visit is saved.
    /// </summary>
    private async Task RefuseRowsAboutAsync(Guid itemId)
    {
        IReadOnlyList<string> tables = await _database.QueryAsync(
            """SELECT "name" FROM "sqlite_master" WHERE "type" = 'table' AND "name" LIKE 'History\_%' ESCAPE '\';""");
        Assert.True(tables.Count > 0, "History has no table, so nothing can be refused.");

        foreach (string table in tables)
        {
            IReadOnlyList<string> columns = await _database.QueryAsync(
                $"""SELECT "name" FROM pragma_table_info('{table}');""");
            string holdsItem = string.Join(
                " OR ",
                columns.Select(column => $"""lower(CAST(NEW."{column}" AS TEXT)) LIKE '%{itemId:D}%'"""));
            foreach (string change in new[] { "INSERT", "UPDATE" })
            {
                await _database.ExecuteAsync(
                    $"""
                    CREATE TRIGGER "Refuse_{change}_{table}" BEFORE {change} ON "{table}" WHEN {holdsItem}
                    BEGIN
                        SELECT RAISE(ABORT, 'Fake failure of a job');
                    END;
                    """);
            }
        }
    }
}
