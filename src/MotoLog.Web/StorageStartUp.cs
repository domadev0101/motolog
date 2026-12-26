using System.Diagnostics;
using MotoLog.Modules.History.Contracts;
using MotoLog.Modules.MotorcycleState.Contracts;
using MotoLog.Web.Contracts;
using HistoryStart = MotoLog.Modules.History.Contracts.StorageStartResult;
using MotorcycleStateStart = MotoLog.Modules.MotorcycleState.Contracts.StorageStartResult;

namespace MotoLog.Web;

/// <summary>
/// Opens the stored data when the app starts. A failure is an answer, so the app keeps running and can say why.
/// </summary>
internal static class StorageStartUp
{
    public static async Task<StorageStatus> RunAsync(StorageLocation location, IServiceProvider services, ILogger logger)
    {
        switch (location)
        {
            case StorageLocation.Found found:
                return await OpenAsync(found.DatabasePath, services, logger);
            case StorageLocation.Refused refused:
                logger.LogError("The location of the data is refused. {Reason}", refused.Reason);
                return new StorageStatus.NotReady(refused.Reason);
            default:
                throw new UnreachableException();
        }
    }

    private static async Task<StorageStatus> OpenAsync(string databasePath, IServiceProvider services, ILogger logger)
    {
        try
        {
            // SQLite creates the file, but not its folder.
            new FileInfo(databasePath).Directory?.Create();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogError(exception, "The data folder could not be created.");
            return new StorageStatus.NotReady("The data folder could not be created. The details are in the log.");
        }

        // One after the other: both modules use the same file, and an update of its tables locks it.
        if (await services.StartMotorcycleStateAsync() is MotorcycleStateStart.NotReady stateNotReady)
        {
            return new StorageStatus.NotReady(stateNotReady.Reason);
        }

        if (await services.StartHistoryAsync() is HistoryStart.NotReady historyNotReady)
        {
            return new StorageStatus.NotReady(historyNotReady.Reason);
        }

        return new StorageStatus.Ready(databasePath);
    }
}
