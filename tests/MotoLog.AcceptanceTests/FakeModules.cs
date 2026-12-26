using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using MotoLog.Modules.History.Contracts;
using MotoLog.Modules.MotorcycleState.Contracts;

namespace MotoLog.AcceptanceTests;

/// <summary>An item list in memory that can refuse to save or to read, each with a reason.</summary>
internal sealed class FakeItemList : IItemList
{
    public List<ItemView> Stored { get; } = [];

    public List<string> TriedNames { get; } = [];

    public string? NotSavedReason { get; init; }

    public string? NotReadReason { get; set; }

    public Task<ItemSaveResult> AddAsync(string name, CancellationToken cancellationToken = default)
    {
        TriedNames.Add(name);
        if (NotSavedReason is not null)
        {
            return Task.FromResult<ItemSaveResult>(new ItemSaveResult.NotSaved(NotSavedReason));
        }

        var item = new ItemView(Guid.NewGuid(), name);
        Stored.Add(item);
        return Task.FromResult<ItemSaveResult>(new ItemSaveResult.Saved(item.Id));
    }

    public Task<ItemListResult> ListAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<ItemListResult>(
            NotReadReason is null ? new ItemListResult.Read([.. Stored]) : new ItemListResult.NotRead(NotReadReason));
    }
}

/// <summary>Visits in memory that can refuse to save or to read, each with a reason.</summary>
internal sealed class FakeVisits : IVisits
{
    public List<VisitView> Stored { get; } = [];

    public int Tries { get; private set; }

    public string? NotSavedReason { get; init; }

    public string? NotReadReason { get; set; }

    public Task<VisitSaveResult> RecordAsync(
        DateOnly date,
        int odometerReading,
        IReadOnlyList<JobView> jobs,
        CancellationToken cancellationToken = default)
    {
        Tries++;
        if (NotSavedReason is not null)
        {
            return Task.FromResult<VisitSaveResult>(new VisitSaveResult.NotSaved(NotSavedReason));
        }

        var visit = new VisitView(Guid.NewGuid(), date, odometerReading, jobs);
        Stored.Add(visit);
        return Task.FromResult<VisitSaveResult>(new VisitSaveResult.Saved(visit.Id));
    }

    public Task<VisitListResult> ListAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<VisitListResult>(
            NotReadReason is null ? new VisitListResult.Read([.. Stored]) : new VisitListResult.NotRead(NotReadReason));
    }
}

/// <summary>The Development environment, for a page that asks where it runs.</summary>
internal sealed class FakeDevelopmentEnvironment : IWebHostEnvironment
{
    public string EnvironmentName { get; set; } = "Development";

    public string ApplicationName { get; set; } = "MotoLog.Web";

    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

    public string WebRootPath { get; set; } = AppContext.BaseDirectory;

    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
}
