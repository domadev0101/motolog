using System.Diagnostics.CodeAnalysis;
using MotoLog.Modules.History.Contracts;

namespace MotoLog.Modules.History;

/// <summary>
/// A service visit with its jobs as one whole. It always has at least one job.
/// </summary>
internal sealed class Visit
{
    private readonly List<Job> _jobs = [];

    // Leaves the jobs empty, so only TryRecord and the storage, which fills them in, may use it.
    private Visit(Guid id, DateOnly date, int odometerReading)
    {
        Id = id;
        Date = date;
        OdometerReading = odometerReading;
    }

    public Guid Id { get; }

    public DateOnly Date { get; }

    public int OdometerReading { get; }

    public IReadOnlyList<Job> Jobs => _jobs;

    /// <summary>Records a visit with its jobs in the given order, or refuses it with a reason.</summary>
    public static bool TryRecord(
        Guid id,
        DateOnly date,
        int odometerReading,
        IReadOnlyList<JobView> jobs,
        [NotNullWhen(true)] out Visit? visit,
        [NotNullWhen(false)] out string? refusal)
    {
        if (jobs.Count == 0)
        {
            visit = null;
            refusal = "A visit needs at least one job.";
            return false;
        }

        visit = new Visit(id, date, odometerReading);
        visit._jobs.AddRange(jobs.Select((job, position) => new Job(position, job.ItemId, job.Kind)));
        refusal = null;
        return true;
    }
}
