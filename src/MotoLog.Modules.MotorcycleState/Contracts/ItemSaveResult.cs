namespace MotoLog.Modules.MotorcycleState.Contracts;

/// <summary>
/// The answer to saving an item: saved, or not saved with a reason.
/// </summary>
public abstract record ItemSaveResult
{
    /// <summary>The item is stored under this identifier.</summary>
    public sealed record Saved(Guid ItemId) : ItemSaveResult;

    /// <summary>Nothing is stored.</summary>
    public sealed record NotSaved(string Reason) : ItemSaveResult;
}
