using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MotoLog.Modules.MotorcycleState.Contracts;

namespace MotoLog.Modules.MotorcycleState.Storage;

/// <summary>
/// Registers the storage of the module and holds its connection settings.
/// </summary>
internal static class StorageRegistration
{
    // SQLite waits for a busy file without looking at cancellation, so one wait has to stay well below the start-up limit.
    private const int BusyTimeoutSeconds = 1;

    public static void AddStorage(IServiceCollection services, string databasePath)
    {
        services.AddDbContextFactory<MotorcycleStateContext>(options => UseModuleDatabase(options, databasePath));
        services.AddSingleton<IItemList, ItemList>();
        services.AddSingleton(provider => new StorageStart(
            ConnectionString(databasePath, SqliteOpenMode.ReadWriteCreate),
            provider.GetRequiredService<IDbContextFactory<MotorcycleStateContext>>(),
            provider.GetRequiredService<ILogger<StorageStart>>()));
    }

    public static void UseModuleDatabase(DbContextOptionsBuilder options, string databasePath)
    {
        // Without the right to create the file: a file that disappears must be an error, not a new empty database.
        options.UseSqlite(
            ConnectionString(databasePath, SqliteOpenMode.ReadWrite),
            sqlite => sqlite.MigrationsHistoryTable(MotorcycleStateContext.TablePrefix + "MigrationsHistory"));
    }

    private static string ConnectionString(string databasePath, SqliteOpenMode mode)
    {
        return new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = mode,
            // A pooled connection keeps the file open and would hide a problem with it.
            Pooling = false,
            DefaultTimeout = BusyTimeoutSeconds,
        }.ToString();
    }
}
