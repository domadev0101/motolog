namespace MotoLog.Modules.MotorcycleState.Contracts;

/// <summary>
/// The answer to starting the module's storage: ready, or not ready with a reason.
/// </summary>
public abstract record StorageStartResult
{
    /// <summary>The module can read and save.</summary>
    public sealed record Ready : StorageStartResult;

    /// <summary>The stored data cannot be opened or written.</summary>
    public sealed record NotReady(string Reason) : StorageStartResult;
}
