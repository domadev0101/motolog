using MotoLog.Modules.History.Contracts;

namespace MotoLog.Modules.History;

/// <summary>
/// One job of a visit: what was done to which item. The item is only an identifier given by MotorcycleState.
/// </summary>
internal sealed class Job(int position, Guid itemId, JobKind kind)
{
    /// <summary>The place of the job in its visit, because the order of the jobs is part of the visit.</summary>
    public int Position { get; } = position;

    public Guid ItemId { get; } = itemId;

    public JobKind Kind { get; } = kind;
}
