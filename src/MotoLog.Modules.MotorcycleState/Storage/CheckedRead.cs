using Microsoft.EntityFrameworkCore;

namespace MotoLog.Modules.MotorcycleState.Storage;

/// <summary>
/// The only way to read the module's tables: checks every stored value first, and reads only when none is damaged.
/// EF Core cannot do the check, because it gets values that are already converted: bytes in a name arrive as text.
/// History has its own copy on purpose (PD8 in docs/plans/at-41/plan.md).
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
    // Accepted is only the form the app writes: docs/plans/at-41/plan.md, "Accepted form of each column".
    // - typeof() comes first, so that NULL gives "damaged" and not an unknown result.
    // - length() and GLOB stop at a NUL character, so the length of an identifier is counted in bytes.
    // - A name can be any text, also empty, because the app saves it.
    private const string DamagedPlaces =
        $"""
        SELECT 'MotorcycleState_Items.Id' AS "Value" FROM "MotorcycleState_Items"
        WHERE NOT (typeof("Id") = 'text' AND length(CAST("Id" AS BLOB)) = 36 AND "Id" GLOB '{IdentifierPattern}')
        UNION
        SELECT 'MotorcycleState_Items.Name' FROM "MotorcycleState_Items"
        WHERE NOT (typeof("Name") = 'text')
        """;

    /// <summary>Runs the read in a new context, or throws <see cref="DamagedDataException"/> before it.</summary>
    public static async Task<T> RunAsync<T>(
        IDbContextFactory<MotorcycleStateContext> contexts,
        Func<MotorcycleStateContext, CancellationToken, Task<T>> read,
        CancellationToken cancellationToken)
    {
        await using MotorcycleStateContext context = await contexts.CreateDbContextAsync(cancellationToken);
        List<string> damaged = await context.Database
            .SqlQueryRaw<string>(DamagedPlaces)
            .ToListAsync(cancellationToken);
        if (damaged.Count > 0)
        {
            throw new DamagedDataException(damaged);
        }

        return await read(context, cancellationToken);
    }
}
