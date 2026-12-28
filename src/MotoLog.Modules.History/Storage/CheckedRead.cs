using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MotoLog.Modules.History.Contracts;

namespace MotoLog.Modules.History.Storage;

/// <summary>
/// The only way to read the module's tables: checks every stored value first, and reads only when none is damaged.
/// EF Core cannot do the check, because it gets values that are already converted: text in a number arrives as 0.
/// </summary>
internal static class CheckedRead
{
    private const string IdentifierPattern =
        "[0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F]"
        + "-[0-9A-F][0-9A-F][0-9A-F][0-9A-F]"
        + "-[0-9A-F][0-9A-F][0-9A-F][0-9A-F]"
        + "-[0-9A-F][0-9A-F][0-9A-F][0-9A-F]"
        + "-[0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F][0-9A-F]";

    // Returns the names of the damaged places and never a stored value.
    // {0} is a JSON list of the known kinds, {1} and {2} are the limits of int. The limits are parameters, because
    // EF Core logs the text of the query, and there they could be taken for a stored value.
    // Accepted is only the form the app writes: docs/plans/at-41/plan.md, "Accepted form of each column".
    // - typeof() comes first, so that NULL gives "damaged" and not an unknown result.
    // - length() and GLOB stop at a NUL character, so the length of an identifier is counted in bytes.
    // - date() turns 2001-02-30 into another day, so a real day is one that stays the same.
    private const string DamagedPlaces =
        $$"""
        SELECT 'History_Visits.Id' AS "Value" FROM "History_Visits"
        WHERE NOT (typeof("Id") = 'text' AND length(CAST("Id" AS BLOB)) = 36 AND "Id" GLOB '{{IdentifierPattern}}')
        UNION
        SELECT 'History_Visits.Date' FROM "History_Visits"
        WHERE NOT (typeof("Date") = 'text' AND date("Date") IS "Date" AND "Date" >= '0001-01-01')
        UNION
        SELECT 'History_Visits.OdometerReading' FROM "History_Visits"
        WHERE NOT (typeof("OdometerReading") = 'integer' AND "OdometerReading" >= {1} AND "OdometerReading" <= {2})
        UNION
        SELECT 'History_Jobs.VisitId' FROM "History_Jobs"
        WHERE NOT (typeof("VisitId") = 'text' AND length(CAST("VisitId" AS BLOB)) = 36 AND "VisitId" GLOB '{{IdentifierPattern}}')
        UNION
        SELECT 'History_Jobs.Position' FROM "History_Jobs"
        WHERE NOT (typeof("Position") = 'integer' AND "Position" >= 0 AND "Position" <= {2})
        UNION
        SELECT 'History_Jobs.ItemId' FROM "History_Jobs"
        WHERE NOT (typeof("ItemId") = 'text' AND length(CAST("ItemId" AS BLOB)) = 36 AND "ItemId" GLOB '{{IdentifierPattern}}')
        UNION
        SELECT 'History_Jobs.Kind' FROM "History_Jobs"
        WHERE NOT (typeof("Kind") = 'text' AND "Kind" IN (SELECT "value" FROM json_each({0})))
        UNION
        SELECT 'job without its visit' FROM "History_Jobs" AS j
        WHERE NOT EXISTS (SELECT 1 FROM "History_Visits" AS v WHERE v."Id" = j."VisitId")
        UNION
        SELECT 'visit without a job' FROM "History_Visits" AS v
        WHERE NOT EXISTS (SELECT 1 FROM "History_Jobs" AS j WHERE j."VisitId" = v."Id")
        """;

    /// <summary>Runs the read in a new context, or throws <see cref="DamagedDataException"/> before it.</summary>
    public static async Task<T> RunAsync<T>(
        IDbContextFactory<HistoryContext> contexts,
        Func<HistoryContext, CancellationToken, Task<T>> read,
        CancellationToken cancellationToken)
    {
        await using HistoryContext context = await contexts.CreateDbContextAsync(cancellationToken);
        string knownKinds = JsonSerializer.Serialize(Enum.GetNames<JobKind>());
        List<string> damaged = await context.Database
            .SqlQueryRaw<string>(DamagedPlaces, knownKinds, int.MinValue, int.MaxValue)
            .ToListAsync(cancellationToken);
        if (damaged.Count > 0)
        {
            throw new DamagedDataException(damaged);
        }

        return await read(context, cancellationToken);
    }
}
