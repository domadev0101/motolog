using Microsoft.Extensions.DependencyInjection;
using MotoLog.Modules.MotorcycleState.Storage;

namespace MotoLog.Modules.MotorcycleState.Contracts;

/// <summary>
/// Registration and start-up of the module, called by Web.
/// </summary>
public static class MotorcycleStateModule
{
    /// <summary>Registers <see cref="IItemList"/> with its storage in the given database file.</summary>
    public static IServiceCollection AddMotorcycleState(this IServiceCollection services, string databasePath)
    {
        StorageRegistration.AddStorage(services, databasePath);
        return services;
    }

    /// <summary>
    /// Creates or updates the module's own tables and checks that the file can be written.
    /// Ends within 10 seconds; a failure is an answer, not an exception.
    /// </summary>
    public static Task<StorageStartResult> StartMotorcycleStateAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        return services.GetRequiredService<StorageStart>().RunAsync(cancellationToken);
    }
}
