using System.Text;
using System.Text.RegularExpressions;
using MotoLog.Modules.History.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

// AT-41, phase 1: one damaged value, or records that do not fit together, give "not read" with a reason and a log entry.
// The accepted form of each column is in docs/plans/at-41/plan.md, the cases are in test-plan.md (T1 to T5).
public sealed class DamagedVisitTests : IDisposable
{
    // The exact names of decision TD2.
    private const string JobWithoutVisit = "job without its visit";
    private const string VisitWithoutJob = "visit without a job";

    private static readonly Guid _fakePads = Guid.Parse("cccccccc-0000-4000-8000-000000000003");
    private static readonly Guid _fakeFluid = Guid.Parse("aaaaaaaa-0000-4000-8000-000000000001");

    private readonly TemporaryDatabase _database = new();

    // "distinctive" is false for a value that can be in the log for another reason, so it is not looked for there (TD3).
    [Theory]
    [InlineData("Repair", true)]
    [InlineData("check", false)]
    [InlineData("0", false)]
    [InlineData("7", false)]
    public async Task Visit_WithUnknownKind_IsNotRead(string kind, bool distinctive)
    {
        // Given two saved visits, and a kind that does not exist in the second job of one of them
        await using var host = new HistoryHost(_database.FilePath);
        VisitView[] visits = await SaveTwoVisitsAsync(host);
        byte[] undamaged = await ReadFileAsync();
        string planted = await PlantAsync(visits[0].Id, "History_Jobs.Kind", $"'{kind}'", "text");

        // When the visits are read
        string reason = await ReadDamagedAsync(host);

        // Then the damage is reported, and the module works again when the value is put right
        AssertReported(host, reason, "History_Jobs.Kind");
        if (distinctive)
        {
            AssertNotRevealed(host, reason, planted);
        }

        await AssertReadAfterRepairAsync(host, undamaged, visits);
    }

    // The value is an SQL expression; {value} is the undamaged value of the column.
    [Theory]
    [InlineData("History_Jobs.ItemId", "'fake-identifier'", "text", true)]
    [InlineData("History_Jobs.ItemId", "lower({value})", "text", true)]
    [InlineData("History_Jobs.ItemId", "'{' || {value} || '}'", "text", true)]
    [InlineData("History_Jobs.ItemId", "replace({value}, '-', '')", "text", true)]
    [InlineData("History_Jobs.ItemId", "{value} || char(0) || 'fake tail'", "text", true)]
    // The same damage in both columns: job and visit still match, so only the check of the content can see it.
    [InlineData("History_Visits.Id + History_Jobs.VisitId", "lower({value})", "text", true)]
    [InlineData("History_Visits.Id + History_Jobs.VisitId", "'fake-identifier'", "text", true)]
    [InlineData("History_Visits.Date", "'fake-date'", "text", true)]
    [InlineData("History_Visits.Date", "'2001-02-30'", "text", true)]
    [InlineData("History_Visits.Date", "'0000-01-01'", "text", true)]
    [InlineData("History_Visits.Date", "{value} || ' 00:00:00'", "text", true)]
    [InlineData("History_Visits.Date", "{value} || char(0) || 'fake tail'", "text", true)]
    [InlineData("History_Visits.OdometerReading", "'fake-reading'", "text", true)]
    [InlineData("History_Visits.OdometerReading", "12.5", "real", false)]
    [InlineData("History_Visits.OdometerReading", "2147483648", "integer", true)]
    [InlineData("History_Visits.OdometerReading", "-2147483649", "integer", true)]
    [InlineData("History_Jobs.Position", "-1", "integer", false)]
    [InlineData("History_Jobs.Position", "1.5", "real", false)]
    [InlineData("History_Jobs.Position", "2147483648", "integer", true)]
    [InlineData("History_Jobs.Position", "'fake-position'", "text", true)]
    public async Task Visit_WithDamagedValue_IsNotRead(string columns, string value, string storedAs, bool distinctive)
    {
        // Given two saved visits, and a value in one of them that the app never writes
        await using var host = new HistoryHost(_database.FilePath);
        VisitView[] visits = await SaveTwoVisitsAsync(host);
        byte[] undamaged = await ReadFileAsync();
        string[] places = columns.Split(" + ");
        string planted = "";
        foreach (string place in places)
        {
            planted = await PlantAsync(visits[0].Id, place, value, storedAs);
        }

        // When the visits are read
        string reason = await ReadDamagedAsync(host);

        // Then the damage is reported, and the module works again when the value is put right
        AssertReported(host, reason, places);
        if (distinctive)
        {
            AssertNotRevealed(host, reason, planted);
        }

        await AssertReadAfterRepairAsync(host, undamaged, visits);
    }

    [Fact]
    public async Task Job_WithoutItsVisit_IsNotRead()
    {
        // Given two saved visits, and one of them removed without its two jobs
        await using var host = new HistoryHost(_database.FilePath);
        VisitView[] visits = await SaveTwoVisitsAsync(host);
        byte[] undamaged = await ReadFileAsync();
        await RemoveAsync("History_Visits", "Id", visits[0].Id);
        Assert.Equal(["1"], await _database.QueryAsync("""SELECT CAST(count(*) AS TEXT) FROM "History_Visits";"""));
        Assert.Equal(["3"], await _database.QueryAsync("""SELECT CAST(count(*) AS TEXT) FROM "History_Jobs";"""));

        // When the visits are read
        string reason = await ReadDamagedAsync(host);

        // Then the lost jobs are reported, not left out
        AssertReported(host, reason, JobWithoutVisit);
        Assert.DoesNotContain(host.LoggedProblems(), text => Names(text, VisitWithoutJob));
        AssertNotRevealed(host, reason, visits[0].Id.ToString());
        await AssertReadAfterRepairAsync(host, undamaged, visits);
    }

    [Fact]
    public async Task StoredVisit_WithoutJob_IsNotRead()
    {
        // Given two saved visits, and the jobs of one of them removed
        await using var host = new HistoryHost(_database.FilePath);
        VisitView[] visits = await SaveTwoVisitsAsync(host);
        byte[] undamaged = await ReadFileAsync();
        await RemoveAsync("History_Jobs", "VisitId", visits[0].Id);
        Assert.Equal(["2"], await _database.QueryAsync("""SELECT CAST(count(*) AS TEXT) FROM "History_Visits";"""));
        Assert.Equal(["1"], await _database.QueryAsync("""SELECT CAST(count(*) AS TEXT) FROM "History_Jobs";"""));

        // When the visits are read
        string reason = await ReadDamagedAsync(host);

        // Then the visit is reported, not shown without jobs
        AssertReported(host, reason, VisitWithoutJob);
        Assert.DoesNotContain(host.LoggedProblems(), text => Names(text, JobWithoutVisit));
        AssertNotRevealed(host, reason, visits[0].Id.ToString());
        await AssertReadAfterRepairAsync(host, undamaged, visits);
    }

    [Fact]
    public async Task SeveralDamagedPlaces_AreAllLogged()
    {
        // Given three saved visits: a damaged item in one, a damaged odometer reading in another, no jobs in the third
        await using var host = new HistoryHost(_database.FilePath);
        VisitView[] visits = await SaveTwoVisitsAsync(host);
        VisitView third = await host.RecordSavedAsync(
            new DateOnly(2001, 12, 1),
            13_131,
            new JobView(_fakeFluid, JobKind.Check));
        await PlantAsync(visits[0].Id, "History_Jobs.ItemId", "'fake-identifier'", "text");
        await PlantAsync(visits[1].Id, "History_Visits.OdometerReading", "'fake-reading'", "text");
        await RemoveAsync("History_Jobs", "VisitId", third.Id);

        // When the visits are read
        string reason = await ReadDamagedAsync(host);

        // Then the log names all three places, not only the first
        AssertReported(host, reason, "History_Jobs.ItemId", "History_Visits.OdometerReading", VisitWithoutJob);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    /// <summary>Starts the module and saves two visits. The first has two jobs, and the tests damage it.</summary>
    private static async Task<VisitView[]> SaveTwoVisitsAsync(HistoryHost host)
    {
        await host.StartReadyAsync();
        VisitView first = await host.RecordSavedAsync(
            new DateOnly(2001, 3, 31),
            11_111,
            new JobView(_fakePads, JobKind.Replacement),
            new JobView(_fakeFluid, JobKind.Check));
        VisitView second = await host.RecordSavedAsync(
            new DateOnly(2001, 10, 1),
            12_345,
            new JobView(_fakePads, JobKind.Check));
        return [first, second];
    }

    /// <summary>
    /// Puts a value into one column of a visit, or of its second job, past the module. Proves that SQLite really holds
    /// it in the expected type, so that no test is red because of a failed setup. Returns the stored text.
    /// </summary>
    private async Task<string> PlantAsync(Guid visitId, string place, string value, string storedAs)
    {
        string[] parts = place.Split('.');
        (string table, string column) = (parts[0], parts[1]);
        string id = visitId.ToString().ToUpperInvariant();
        string rows = (table, column) switch
        {
            ("History_Visits", _) => $"""
                "Id" = '{id}'
                """,
            // All jobs of the visit, so that they still belong together.
            (_, "VisitId") => $"""
                "VisitId" = '{id}'
                """,
            _ => $"""
                "VisitId" = '{id}' AND "Position" = 1
                """,
        };
        string expression = value.Replace("{value}", $"\"{column}\"", StringComparison.Ordinal);

        IReadOnlyList<string> found = await _database.QueryAsync(
            $"""SELECT CAST(rowid AS TEXT) FROM "{table}" WHERE {rows};""");
        Assert.True(found.Count > 0, $"No row to damage in {place}.");
        IReadOnlyList<string> expected = await _database.QueryAsync(
            $"""SELECT hex({expression}) FROM "{table}" WHERE {rows};""");

        await _database.ExecuteAsync(
            $"""PRAGMA foreign_keys = OFF; UPDATE "{table}" SET "{column}" = {expression} WHERE {rows};""");

        IReadOnlyList<string> stored = await _database.QueryAsync(
            $"""SELECT typeof("{column}") || ':' || hex("{column}") FROM "{table}" WHERE rowid IN ({string.Join(", ", found)});""");
        Assert.Equal(expected.Select(hex => $"{storedAs}:{hex}"), stored);
        return Encoding.UTF8.GetString(Convert.FromHexString(expected[0]));
    }

    private Task RemoveAsync(string table, string column, Guid id)
    {
        return _database.ExecuteAsync(
            $"""PRAGMA foreign_keys = OFF; DELETE FROM "{table}" WHERE "{column}" = '{id.ToString().ToUpperInvariant()}';""");
    }

    /// <summary>Reads the list, asserts that it is "not read" and that the file is unchanged, and returns the reason.</summary>
    private async Task<string> ReadDamagedAsync(HistoryHost host)
    {
        byte[] before = await ReadFileAsync();
        VisitListResult result = await host.ListAsync();
        byte[] after = await ReadFileAsync();

        var notRead = Assert.IsType<VisitListResult.NotRead>(result);
        Assert.True(before.AsSpan().SequenceEqual(after), "Reading changed the data file.");
        return notRead.Reason;
    }

    private static void AssertReported(HistoryHost host, string reason, params string[] places)
    {
        // The two required parts of the reason are decision TD1; the rest of the sentence is free.
        Assert.Contains("stored record", reason, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("damaged", reason, StringComparison.OrdinalIgnoreCase);

        IReadOnlyList<string> problems = host.LoggedProblems();
        Assert.All(
            places,
            place => Assert.True(problems.Any(text => Names(text, place)), $"The log of History does not name \"{place}\"."));
    }

    /// <summary>
    /// Asserts that neither the reason nor any log entry holds the value. A value with a NUL character is looked for
    /// in its parts, and one in braces without them.
    /// </summary>
    private static void AssertNotRevealed(HistoryHost host, string reason, string planted)
    {
        foreach (string part in planted.Split('\0'))
        {
            string secret = part.Trim('{', '}');
            Assert.DoesNotContain(secret, reason, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(
                host.AllLoggedTexts(),
                text => text.Contains(secret, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>Puts the undamaged file back and asserts that the same running module reads the whole list.</summary>
    private async Task AssertReadAfterRepairAsync(HistoryHost host, byte[] undamaged, VisitView[] visits)
    {
        await File.WriteAllBytesAsync(_database.FilePath, undamaged, TestContext.Current.CancellationToken);
        await host.AssertStoredAsync(visits);
    }

    // As a whole name, so that a longer name that only starts the same does not count.
    private static bool Names(string text, string place)
    {
        return Regex.IsMatch(text, $@"(?<!\w){Regex.Escape(place)}(?!\w)", RegexOptions.CultureInvariant);
    }

    private Task<byte[]> ReadFileAsync()
    {
        return File.ReadAllBytesAsync(_database.FilePath, TestContext.Current.CancellationToken);
    }
}
