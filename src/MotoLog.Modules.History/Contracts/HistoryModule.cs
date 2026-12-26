using Microsoft.Extensions.DependencyInjection;
using MotoLog.Modules.History.Storage;

namespace MotoLog.Modules.History.Contracts;

/// <summary>
/// Registration and start-up of the module, called by Web.
/// </summary>
public static class HistoryModule
{
    /// <summary>Registers <see cref="IVisits"/> with its storage in the given database file.</summary>
    public static IServiceCollection AddHistory(this IServiceCollection services, string databasePath)
    {
        StorageRegistration.AddStorage(services, databasePath);
        return services;
    }

    /// <summary>
    /// Creates or updates the module's own tables and checks that the file can be written.
    /// Ends within 10 seconds; a failure is an answer, not an exception.
    /// </summary>
    public static Task<StorageStartResult> StartHistoryAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        return services.GetRequiredService<StorageStart>().RunAsync(cancellationToken);
    }
}
