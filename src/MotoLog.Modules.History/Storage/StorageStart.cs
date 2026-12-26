using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using MotoLog.Modules.History.Contracts;

namespace MotoLog.Modules.History.Storage;

/// <summary>
/// Brings the module's tables up to date and checks that the file can be written.
/// It never deletes or replaces the file.
/// </summary>
internal sealed class StorageStart(
    string creatingConnectionString,
    IDbContextFactory<HistoryContext> contexts,
    ILogger<StorageStart> logger)
{
    // The accepted limit is 10 seconds. The rest is for a command that is still waiting for a busy file when the time
    // is up, and for giving back the migration lock after it.
    private static readonly TimeSpan _timeLimit = TimeSpan.FromSeconds(7);

    public async Task<StorageStartResult> RunAsync(CancellationToken cancellationToken)
    {
        using var limited = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limited.CancelAfter(_timeLimit);

        try
        {
            await PrepareFileAsync(limited.Token);
            await using HistoryContext context = await contexts.CreateDbContextAsync(limited.Token);
            await context.Database.MigrateAsync(limited.Token);
            await CheckFileCanBeWrittenAsync(context, limited.Token);
            return new StorageStartResult.Ready();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException exception)
        {
            // EF Core waits without end for the lock that an interrupted update left in the file.
            logger.LogError(
                exception,
                "Start-up of the storage did not end in time. A row left in the table __EFMigrationsLock can be the cause.");
            return new StorageStartResult.NotReady(
                "Opening the data took too long. An earlier update of the data file may have been interrupted.");
        }
        catch (Exception exception)
        {
            // Every failure is an answer here: the app has to keep running and say why the data cannot be opened.
            logger.LogError(exception, "The storage could not be started.");
            return new StorageStartResult.NotReady(StorageFailure.ReasonFor(exception));
        }
    }

    /// <summary>
    /// Creates a missing file and keeps it out of WAL mode, which EF Core turns on for a file it creates itself.
    /// With WAL, saving stays broken in all modules after a lost write permission is given back.
    /// </summary>
    private async Task PrepareFileAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(creatingConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA journal_mode = DELETE;";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// Writes a visit and takes it back. Only a real write shows a missing permission:
    /// SQLite opens a read-only file without an error.
    /// </summary>
    private static async Task CheckFileCanBeWrittenAsync(HistoryContext context, CancellationToken cancellationToken)
    {
        JobView[] jobs = [new JobView(Guid.CreateVersion7(), JobKind.Check)];
        if (!Visit.TryRecord(Guid.CreateVersion7(), DateOnly.MinValue, 0, jobs, out Visit? visit, out string? refusal))
        {
            throw new InvalidOperationException($"The visit for the write check was refused: {refusal}");
        }

        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        context.Visits.Add(visit);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.RollbackAsync(cancellationToken);
    }
}
