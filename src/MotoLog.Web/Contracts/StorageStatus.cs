namespace MotoLog.Web.Contracts;

/// <summary>
/// What the start of the app found out about the stored data. The trial page gets it as a service.
/// </summary>
public abstract record StorageStatus
{
    /// <summary>The location and both modules are ready.</summary>
    public sealed record Ready(string DatabasePath) : StorageStatus;

    /// <summary>The location or a module is not ready.</summary>
    public sealed record NotReady(string Reason) : StorageStatus;
}
