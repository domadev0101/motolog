namespace MotoLog.Modules.History.Contracts;

/// <summary>
/// What was done to an item during a visit.
/// </summary>
public enum JobKind
{
    /// <summary>The item was replaced.</summary>
    Replacement,

    /// <summary>The item was checked.</summary>
    Check,
}
