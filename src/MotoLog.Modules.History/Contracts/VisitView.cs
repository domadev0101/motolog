namespace MotoLog.Modules.History.Contracts;

/// <summary>
/// A visit as other modules and Web see it. The jobs are in the order in which they were recorded.
/// </summary>
public sealed record VisitView(Guid Id, DateOnly Date, int OdometerReading, IReadOnlyList<JobView> Jobs);
