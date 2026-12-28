using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MotoLog.Modules.MotorcycleState.Contracts;
using Xunit;

namespace MotoLog.AcceptanceTests;

/// <summary>
/// The MotorcycleState module as Web runs it, reached only through its contract.
/// A restart is a disposed host and a new one on the same file.
/// </summary>
internal sealed class MotorcycleStateHost : IAsyncDisposable
{
    private readonly LogRecorder _log = new();
    private readonly ServiceProvider _services;

    public MotorcycleStateHost(string databasePath)
    {
        var services = new ServiceCollection();
        // All levels, because a stored value must not reach the log at any of them. The default starts at Information.
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_log));
        services.AddMotorcycleState(databasePath);
        _services = services.BuildServiceProvider(validateScopes: true);
    }

    public Task<StorageStartResult> StartAsync()
    {
        return _services.StartMotorcycleStateAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Starts the module as a step before the tested behaviour; the test stops here when it is not ready.</summary>
    public async Task StartReadyAsync()
    {
        Assert.IsType<StorageStartResult.Ready>(await StartAsync());
    }

    public async Task<ItemSaveResult> AddAsync(string name)
    {
        await using AsyncServiceScope scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IItemList>()
            .AddAsync(name, TestContext.Current.CancellationToken);
    }

    /// <summary>Adds an item that has to be saved and returns it as it should be read back.</summary>
    public async Task<ItemView> AddSavedAsync(string name)
    {
        var saved = Assert.IsType<ItemSaveResult.Saved>(await AddAsync(name));
        return new ItemView(saved.ItemId, name);
    }

    public async Task<ItemListResult> ListAsync()
    {
        await using AsyncServiceScope scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IItemList>()
            .ListAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Asserts that the module itself logged a problem.</summary>
    public void AssertModuleLoggedProblem()
    {
        _log.AssertModuleLoggedProblem("MotorcycleState");
    }

    /// <summary>The texts of the warnings and errors that the module itself logged.</summary>
    public IReadOnlyList<string> LoggedProblems()
    {
        return _log.ProblemsOf("MotorcycleState");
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
}
