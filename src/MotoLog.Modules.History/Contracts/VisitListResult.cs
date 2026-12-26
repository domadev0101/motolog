namespace MotoLog.Modules.History.Contracts;

/// <summary>
/// The answer to reading the visits: read, or not read with a reason.
/// </summary>
public abstract record VisitListResult
{
    /// <summary>The stored visits; empty only when none is stored.</summary>
    public sealed record Read(IReadOnlyList<VisitView> Visits) : VisitListResult;

    /// <summary>The visits could not be read.</summary>
    public sealed record NotRead(string Reason) : VisitListResult;
}
