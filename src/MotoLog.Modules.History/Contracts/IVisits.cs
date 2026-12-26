namespace MotoLog.Modules.History.Contracts;

/// <summary>
/// The service visits of the motorcycle, kept in the module's own storage.
/// </summary>
public interface IVisits
{
    /// <summary>
    /// Records a visit with its jobs as one whole. The module gives it its identifier.
    /// A visit without a job is refused.
    /// </summary>
    Task<VisitSaveResult> RecordAsync(
        DateOnly date,
        int odometerReading,
        IReadOnlyList<JobView> jobs,
        CancellationToken cancellationToken = default);

    /// <summary>Reads all visits. A failed read is never an empty list.</summary>
    Task<VisitListResult> ListAsync(CancellationToken cancellationToken = default);
}
