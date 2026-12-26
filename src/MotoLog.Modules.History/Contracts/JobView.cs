namespace MotoLog.Modules.History.Contracts;

/// <summary>
/// One job of a visit: what was done to which item. The item is only an identifier given by MotorcycleState.
/// </summary>
public sealed record JobView(Guid ItemId, JobKind Kind);
