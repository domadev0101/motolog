using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MotoLog.Modules.History.Contracts;

namespace MotoLog.Modules.History.Storage;

/// <summary>
/// The visits in the module's own tables. Every operation uses a new context.
/// </summary>
internal sealed class Visits(
    IDbContextFactory<HistoryContext> contexts,
    ILogger<Visits> logger) : IVisits
{
    public async Task<VisitSaveResult> RecordAsync(
        DateOnly date,
        int odometerReading,
        IReadOnlyList<JobView> jobs,
        CancellationToken cancellationToken = default)
    {
        if (!Visit.TryRecord(Guid.CreateVersion7(), date, odometerReading, jobs, out Visit? visit, out string? refusal))
        {
            return new VisitSaveResult.Refused(refusal);
        }

        try
        {
            await using HistoryContext context = await contexts.CreateDbContextAsync(cancellationToken);
            context.Visits.Add(visit);
            // One call, so the visit and its jobs are stored in one transaction.
            await context.SaveChangesAsync(cancellationToken);
            return new VisitSaveResult.Saved(visit.Id);
        }
        catch (Exception exception) when (StorageFailure.IsStorageError(exception))
        {
            logger.LogError(exception, "A visit could not be saved.");
            return new VisitSaveResult.NotSaved(StorageFailure.ReasonFor(exception));
        }
    }

    public async Task<VisitListResult> ListAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            List<VisitView> visits = await CheckedRead.RunAsync(
                contexts,
                (context, token) => context.Visits
                    .AsNoTracking()
                    .OrderBy(visit => visit.Id)
                    .Select(visit => new VisitView(
                        visit.Id,
                        visit.Date,
                        visit.OdometerReading,
                        visit.Jobs
                            .OrderBy(job => job.Position)
                            .Select(job => new JobView(job.ItemId, job.Kind))
                            .ToList()))
                    .ToListAsync(token),
                cancellationToken);
            return new VisitListResult.Read(visits);
        }
        catch (Exception exception) when (StorageFailure.IsStorageError(exception))
        {
            logger.LogError(exception, "The visits could not be read.");
            return new VisitListResult.NotRead(StorageFailure.ReasonFor(exception));
        }
    }
}
