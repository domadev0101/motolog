namespace MotoLog.Modules.History.Contracts;

/// <summary>
/// The answer to recording a visit: saved, refused by a rule, or not saved because of a failure.
/// </summary>
public abstract record VisitSaveResult
{
    /// <summary>The visit and all its jobs are stored under this identifier.</summary>
    public sealed record Saved(Guid VisitId) : VisitSaveResult;

    /// <summary>The visit breaks a rule, for example it has no job. Nothing is stored; the rider can correct it.</summary>
    public sealed record Refused(string Reason) : VisitSaveResult;

    /// <summary>The storage failed. Nothing is stored.</summary>
    public sealed record NotSaved(string Reason) : VisitSaveResult;
}
