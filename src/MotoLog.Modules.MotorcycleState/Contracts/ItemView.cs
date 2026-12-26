namespace MotoLog.Modules.MotorcycleState.Contracts;

/// <summary>
/// An item as other modules and Web see it.
/// </summary>
public sealed record ItemView(Guid Id, string Name);
