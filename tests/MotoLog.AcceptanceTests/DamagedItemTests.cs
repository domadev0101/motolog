using MotoLog.Modules.MotorcycleState.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

// AT-41, phase 2: one damaged value of an item gives "not read" with a reason and a log entry.
// The accepted form of each column is in docs/plans/at-41/plan.md, the cases are in test-plan.md (T9).
public sealed class DamagedItemTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();

    // The value is an SQL expression; {value} is the undamaged value of the column.
    [Theory]
    [InlineData("MotorcycleState_Items.Id", "'fake-identifier'", "text")]
    [InlineData("MotorcycleState_Items.Id", "lower({value})", "text")]
    [InlineData("MotorcycleState_Items.Id", "'{' || {value} || '}'", "text")]
    [InlineData("MotorcycleState_Items.Id", "replace({value}, '-', '')", "text")]
    [InlineData("MotorcycleState_Items.Id", "{value} || char(0) || 'fake tail'", "text")]
    // CF1: still 36 characters in upper case, with a letter that is not hexadecimal, or a digit in the place of a hyphen.
    [InlineData("MotorcycleState_Items.Id", "'G' || substr({value}, 2)", "text")]
    [InlineData("MotorcycleState_Items.Id", "substr({value}, 1, 8) || '0' || substr({value}, 10)", "text")]
    // Bytes that are readable as text, so only a check of the type can see them. Unreadable bytes are in StoredColumnTests.
    [InlineData("MotorcycleState_Items.Name", "CAST('Fake name as bytes' AS BLOB)", "blob")]
    public async Task Item_WithDamagedValue_IsNotRead(string column, string value, string storedAs)
    {
        // Given two saved items, and a value in one of them that the app never writes
        await using var host = new MotorcycleStateHost(_database.FilePath);
        await host.StartReadyAsync();
        ItemView first = await host.AddSavedAsync("Fake brake pads");
        ItemView second = await host.AddSavedAsync("Fake chain");
        byte[] undamaged = await File.ReadAllBytesAsync(_database.FilePath, TestContext.Current.CancellationToken);
        string planted = await DamagedData.PlantAsync(
            _database,
            column,
            $"""
            "Id" = '{first.Id.ToString().ToUpperInvariant()}'
            """,
            value,
            storedAs);

        // When the items are read
        ItemListResult result = await DamagedData.ReadWithoutChangeAsync(_database, host.ListAsync);

        // Then the answer is "not read", the damage is reported, and the value itself is nowhere
        string reason = Assert.IsType<ItemListResult.NotRead>(result).Reason;
        DamagedData.AssertReported(reason, host.LoggedProblems(), column);
        DamagedData.AssertNotRevealed(reason, host.AllLoggedTexts(), planted);

        // And the same running module reads the whole list when the value is put right
        await File.WriteAllBytesAsync(_database.FilePath, undamaged, TestContext.Current.CancellationToken);
        var read = Assert.IsType<ItemListResult.Read>(await host.ListAsync());
        Assert.Equal([first, second], read.Items.OrderBy(item => item.Name, StringComparer.Ordinal));
    }

    public void Dispose()
    {
        _database.Dispose();
    }
}
