using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace MotoLog.AcceptanceTests;

/// <summary>
/// What the tests of damaged data (AT-41) have in common for all modules: planting a value, and what has to be true
/// after the read. The decisions TD1 to TD3 are in docs/plans/at-41/test-plan.md.
/// </summary>
internal static class DamagedData
{
    /// <summary>
    /// Puts a value into the column <paramref name="place"/> (table.column) of the chosen rows, past the module.
    /// The value is an SQL expression; {value} is the undamaged value of the column. Proves that SQLite really holds it
    /// in the expected type, so that no test is red because of a failed setup. Returns the stored text.
    /// </summary>
    public static async Task<string> PlantAsync(
        TemporaryDatabase database,
        string place,
        string rows,
        string value,
        string storedAs)
    {
        string[] parts = place.Split('.');
        (string table, string column) = (parts[0], parts[1]);
        string expression = value.Replace("{value}", $"\"{column}\"", StringComparison.Ordinal);

        IReadOnlyList<string> found = await database.QueryAsync(
            $"""SELECT CAST(rowid AS TEXT) FROM "{table}" WHERE {rows};""");
        Assert.True(found.Count > 0, $"No row to damage in {place}.");
        IReadOnlyList<string> expected = await database.QueryAsync(
            $"""SELECT hex({expression}) FROM "{table}" WHERE {rows};""");

        await database.ExecuteAsync(
            $"""PRAGMA foreign_keys = OFF; UPDATE "{table}" SET "{column}" = {expression} WHERE {rows};""");

        IReadOnlyList<string> stored = await database.QueryAsync(
            $"""SELECT typeof("{column}") || ':' || hex("{column}") FROM "{table}" WHERE rowid IN ({string.Join(", ", found)});""");
        Assert.Equal(expected.Select(hex => $"{storedAs}:{hex}"), stored);
        return Encoding.UTF8.GetString(Convert.FromHexString(expected[0]));
    }

    /// <summary>Runs the read and asserts that the file is the same, byte for byte, before and after it.</summary>
    public static async Task<T> ReadWithoutChangeAsync<T>(TemporaryDatabase database, Func<Task<T>> read)
    {
        byte[] before = await File.ReadAllBytesAsync(database.FilePath, TestContext.Current.CancellationToken);
        T result = await read();
        byte[] after = await File.ReadAllBytesAsync(database.FilePath, TestContext.Current.CancellationToken);
        Assert.True(before.AsSpan().SequenceEqual(after), "Reading changed the data file.");
        return result;
    }

    /// <summary>Asserts that the reason speaks of damaged data and that the module's own log names every place.</summary>
    public static void AssertReported(string reason, IReadOnlyList<string> problems, params string[] places)
    {
        // The two required parts of the reason are decision TD1; the rest of the sentence is free.
        Assert.Contains("stored record", reason, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("damaged", reason, StringComparison.OrdinalIgnoreCase);

        Assert.All(
            places,
            place => Assert.True(problems.Any(text => Names(text, place)), $"The log of the module does not name \"{place}\"."));
    }

    /// <summary>
    /// Asserts that neither the reason nor any log entry holds the value. A value with a NUL character is looked for
    /// in its parts, and one in braces without them.
    /// </summary>
    public static void AssertNotRevealed(string reason, IReadOnlyList<string> logged, string planted)
    {
        foreach (string part in planted.Split('\0'))
        {
            string secret = part.Trim('{', '}');
            Assert.DoesNotContain(secret, reason, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(logged, text => text.Contains(secret, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// Whether the text has this place as a whole name, so that a longer name that only starts the same does not count.
    /// </summary>
    public static bool Names(string text, string place)
    {
        return Regex.IsMatch(text, $@"(?<!\w){Regex.Escape(place)}(?!\w)", RegexOptions.CultureInvariant);
    }
}
