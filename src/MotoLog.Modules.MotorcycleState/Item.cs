namespace MotoLog.Modules.MotorcycleState;

/// <summary>
/// An item of the motorcycle that is replaced or checked, for example the brake pads.
/// </summary>
internal sealed class Item(Guid id, string name)
{
    public Guid Id { get; } = id;

    public string Name { get; } = name;
}
