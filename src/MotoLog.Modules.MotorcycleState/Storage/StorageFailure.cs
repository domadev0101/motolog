using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MotoLog.Modules.MotorcycleState.Storage;

/// <summary>
/// Turns an error of the database into a reason the rider understands. The details belong in the log.
/// </summary>
internal static class StorageFailure
{
    // Result codes of SQLite: https://www.sqlite.org/rescode.html
    private const int Busy = 5;
    private const int Locked = 6;
    private const int ReadOnly = 8;
    private const int InputOutput = 10;
    private const int Corrupt = 11;
    private const int Full = 13;
    private const int CannotOpen = 14;
    private const int NotADatabase = 26;

    public static bool IsStorageError(Exception exception)
    {
        return exception is SqliteException or DbUpdateException or DamagedDataException;
    }

    public static string ReasonFor(Exception exception)
    {
        if (exception is DamagedDataException)
        {
            return "A stored record is damaged and cannot be read. The details are in the log.";
        }

        SqliteException? databaseError = exception as SqliteException ?? exception.InnerException as SqliteException;
        return databaseError?.SqliteErrorCode switch
        {
            Busy or Locked => "The data file is in use by another program.",
            ReadOnly => "The data file cannot be changed, because write permission is missing.",
            InputOutput => "The disk reported an error while the data file was used.",
            Corrupt or NotADatabase => "The data file is damaged or is not a MotoLog data file.",
            Full => "There is no space left for the data file.",
            CannotOpen => "The data file is missing or cannot be opened.",
            _ => "The data file could not be used because of an unexpected error. The details are in the log.",
        };
    }
}
