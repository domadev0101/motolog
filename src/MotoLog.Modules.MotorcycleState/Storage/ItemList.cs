using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MotoLog.Modules.MotorcycleState.Contracts;

namespace MotoLog.Modules.MotorcycleState.Storage;

/// <summary>
/// The items in the module's own table. Every operation uses a new context.
/// </summary>
internal sealed class ItemList(
    IDbContextFactory<MotorcycleStateContext> contexts,
    ILogger<ItemList> logger) : IItemList
{
    public async Task<ItemSaveResult> AddAsync(string name, CancellationToken cancellationToken = default)
    {
        var item = new Item(Guid.CreateVersion7(), name);
        try
        {
            await using MotorcycleStateContext context = await contexts.CreateDbContextAsync(cancellationToken);
            context.Items.Add(item);
            await context.SaveChangesAsync(cancellationToken);
            return new ItemSaveResult.Saved(item.Id);
        }
        catch (Exception exception) when (StorageFailure.IsStorageError(exception))
        {
            logger.LogError(exception, "An item could not be saved.");
            return new ItemSaveResult.NotSaved(StorageFailure.ReasonFor(exception));
        }
    }

    public async Task<ItemListResult> ListAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await using MotorcycleStateContext context = await contexts.CreateDbContextAsync(cancellationToken);
            List<ItemView> items = await context.Items
                .AsNoTracking()
                .OrderBy(item => item.Id)
                .Select(item => new ItemView(item.Id, item.Name))
                .ToListAsync(cancellationToken);
            return new ItemListResult.Read(items);
        }
        catch (Exception exception) when (StorageFailure.IsStorageError(exception))
        {
            logger.LogError(exception, "The items could not be read.");
            return new ItemListResult.NotRead(StorageFailure.ReasonFor(exception));
        }
    }
}
