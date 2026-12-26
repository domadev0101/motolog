namespace MotoLog.Modules.MotorcycleState.Contracts;

/// <summary>
/// The items of the motorcycle, kept in the module's own storage.
/// </summary>
public interface IItemList
{
    /// <summary>Adds an item. The module gives it its identifier.</summary>
    Task<ItemSaveResult> AddAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Reads all items. A failed read is never an empty list.</summary>
    Task<ItemListResult> ListAsync(CancellationToken cancellationToken = default);
}
