using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MotoLog.Modules.History.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

/// <summary>
/// The History module as Web runs it, reached only through its contract.
/// A restart is a disposed host and a new one on the same file.
/// </summary>
internal sealed class HistoryHost : IAsyncDisposable
{
    private readonly LogRecorder _log = new();
    private readonly ServiceProvider _services;

    public HistoryHost(string databasePath)
    {
        var services = new ServiceCollection();
        // All levels, because a stored value must not reach the log at any of them. The default starts at Information.
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_log));
        services.AddHistory(databasePath);
        _services = services.BuildServiceProvider(validateScopes: true);
    }

    public Task<StorageStartResult> StartAsync()
    {
        return _services.StartHistoryAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Starts the module as a step before the tested behaviour; the test stops here when it is not ready.</summary>
    public async Task StartReadyAsync()
    {
        Assert.IsType<StorageStartResult.Ready>(await StartAsync());
    }

    public async Task<VisitSaveResult> RecordAsync(DateOnly date, int odometerReading, params JobView[] jobs)
    {
        await using AsyncServiceScope scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IVisits>()
            .RecordAsync(date, odometerReading, jobs, TestContext.Current.CancellationToken);
    }

    /// <summary>Records a visit that has to be saved and returns it as it should be read back.</summary>
    public async Task<VisitView> RecordSavedAsync(DateOnly date, int odometerReading, params JobView[] jobs)
    {
        var saved = Assert.IsType<VisitSaveResult.Saved>(await RecordAsync(date, odometerReading, jobs));
        return new VisitView(saved.VisitId, date, odometerReading, jobs);
    }

    public async Task<VisitListResult> ListAsync()
    {
        await using AsyncServiceScope scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IVisits>()
            .ListAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Asserts that the list can be read and holds exactly these visits, with their jobs in this order.
    /// The visits are compared by date, because the contract promises no order between them.
    /// </summary>
    public async Task AssertStoredAsync(params VisitView[] expected)
    {
        var read = Assert.IsType<VisitListResult.Read>(await ListAsync());
        Assert.Equal(Describe(expected), Describe(read.Visits));
    }

    /// <summary>Asserts that the module itself logged a problem.</summary>
    public void AssertModuleLoggedProblem()
    {
        _log.AssertModuleLoggedProblem("History");
    }

    /// <summary>The texts of the warnings and errors that the module itself logged.</summary>
    public IReadOnlyList<string> LoggedProblems()
    {
        return _log.ProblemsOf("History");
    }

    /// <summary>The texts of all log entries, also those of EF Core and those below a warning.</summary>
    public IReadOnlyList<string> AllLoggedTexts()
    {
        return _log.AllTexts();
    }

    public ValueTask DisposeAsync()
    {
        return _services.DisposeAsync();
    }

    // As text, because records compare a list of jobs by reference; a failure then also shows the whole visit.
    private static string[] Describe(IEnumerable<VisitView> visits)
    {
        return
        [
            .. visits
                .OrderBy(visit => visit.Date)
                .Select(visit => FormattableString.Invariant(
                    $"{visit.Id} {visit.Date:yyyy-MM-dd} {visit.OdometerReading} km: ")
                    + string.Join(", ", visit.Jobs.Select(job => $"{job.Kind} of {job.ItemId}"))),
        ];
    }
}
