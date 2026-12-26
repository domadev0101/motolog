namespace MotoLog.Modules.MotorcycleState.Contracts;

/// <summary>
/// The answer to reading the items: read, or not read with a reason.
/// </summary>
public abstract record ItemListResult
{
    /// <summary>The stored items; empty only when none is stored.</summary>
    public sealed record Read(IReadOnlyList<ItemView> Items) : ItemListResult;

    /// <summary>The items could not be read.</summary>
    public sealed record NotRead(string Reason) : ItemListResult;
}
