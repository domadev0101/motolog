using MotoLog.Modules.MotorcycleState.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

// AT-8, phase 2: an item survives a restart, and a failure is never shown as saved or as an empty list.
public sealed class ItemStorageTests : IDisposable
{
    private readonly TemporaryDatabase _database = new();

    [Fact]
    public async Task Item_SavedThenReopened_IsUnchanged()
    {
        // Given two saved items
        ItemView pads;
        ItemView fluid;
        await using (var before = new MotorcycleStateHost(_database.FilePath))
        {
            await before.StartReadyAsync();
            pads = await before.AddSavedAsync("Fake brake pads");
            fluid = await before.AddSavedAsync("Fake fluid (płyn, líquido)");
        }

        // When the module is started again on the same file
        await using var after = new MotorcycleStateHost(_database.FilePath);
        await after.StartReadyAsync();
        ItemListResult result = await after.ListAsync();

        // Then both items have the same identifier and name
        var read = Assert.IsType<ItemListResult.Read>(result);
        Assert.Equal([pads, fluid], read.Items.OrderBy(item => item.Name, StringComparer.Ordinal));
        Assert.NotEqual(pads.Id, fluid.Id);
    }

    [Fact]
    public async Task Item_WhenFileIsReadOnly_IsNotSaved()
    {
        // Given a saved item and a file that lost its write permission
        await using var host = new MotorcycleStateHost(_database.FilePath);
        await host.StartReadyAsync();
        ItemView first = await host.AddSavedAsync("Fake chain");
        _database.Lock();

        // When another item is added
        ItemSaveResult result = await host.AddAsync("Fake lost item");

        // Then it is not saved, with a reason, and it is not in the list
        var notSaved = Assert.IsType<ItemSaveResult.NotSaved>(result);
        Assert.False(string.IsNullOrWhiteSpace(notSaved.Reason), "Not saved, but no reason is given.");
        host.AssertModuleLoggedProblem();
        var whileLocked = Assert.IsType<ItemListResult.Read>(await host.ListAsync());
        Assert.Equal([first], whileLocked.Items);

        // And the next save works after the permission is back
        _database.Unlock();
        ItemView second = await host.AddSavedAsync("Fake oil filter");
        var afterUnlock = Assert.IsType<ItemListResult.Read>(await host.ListAsync());
        Assert.Equal([first, second], afterUnlock.Items.OrderBy(item => item.Name, StringComparer.Ordinal));
    }

    [Fact]
    public async Task Item_WhenFileIsDamagedAfterStart_IsNotRead()
    {
        // Given a saved item and a file damaged while the module is running
        await using var host = new MotorcycleStateHost(_database.FilePath);
        await host.StartReadyAsync();
        await host.AddSavedAsync("Fake spark plug");
        byte[] damaged = new byte[new FileInfo(_database.FilePath).Length];
        Array.Fill(damaged, (byte)0xA5);
        await File.WriteAllBytesAsync(_database.FilePath, damaged, TestContext.Current.CancellationToken);

        // When the items are read
        ItemListResult result = await host.ListAsync();

        // Then the answer is "not read" with a reason, not an empty list
        var notRead = Assert.IsType<ItemListResult.NotRead>(result);
        Assert.False(string.IsNullOrWhiteSpace(notRead.Reason), "Not read, but no reason is given.");
        host.AssertModuleLoggedProblem();
    }

    // AT-41, T10: an empty name is good data, because the app accepts and writes it.
    [Fact]
    public async Task Item_WithEmptyName_IsReadUnchanged()
    {
        // Given a saved item with an empty name next to another one
        ItemView unnamed;
        ItemView pads;
        await using (var before = new MotorcycleStateHost(_database.FilePath))
        {
            await before.StartReadyAsync();
            unnamed = await before.AddSavedAsync("");
            pads = await before.AddSavedAsync("Fake brake pads");
        }

        // When the module is started again on the same file
        await using var after = new MotorcycleStateHost(_database.FilePath);
        await after.StartReadyAsync();
        ItemListResult result = await after.ListAsync();

        // Then both items are read back unchanged
        var read = Assert.IsType<ItemListResult.Read>(result);
        Assert.Equal([unnamed, pads], read.Items.OrderBy(item => item.Name, StringComparer.Ordinal));
    }

    public void Dispose()
    {
        _database.Dispose();
    }
}
