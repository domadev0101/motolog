using System.Globalization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MotoLog.Modules.History.Contracts;
using MotoLog.Modules.History.Storage;
using MotoLog.Modules.MotorcycleState.Contracts;
using MotoLog.Modules.MotorcycleState.Storage;
using Xunit;

namespace MotoLog.Modules.Tests;

// The modules share one database file but no code, so each one holds its own copy of the connection settings.
public sealed class StorageSettingsTests
{
    private const string DatabasePath = "never-opened.db";

    [Fact]
    public void ConnectionSettings_OfBothModules_AreTheSame()
    {
        SortedDictionary<string, string> motorcycleState =
            SettingsOf<MotorcycleStateContext>(services => services.AddMotorcycleState(DatabasePath));
        SortedDictionary<string, string> history =
            SettingsOf<HistoryContext>(services => services.AddHistory(DatabasePath));

        string[] differences =
        [
            .. motorcycleState
                .Where(setting => history[setting.Key] != setting.Value)
                .Select(setting =>
                    $"{setting.Key} (MotorcycleState: {setting.Value}, History: {history[setting.Key]})"),
        ];

        Assert.True(
            differences.Length == 0,
            $"The modules open the same file with different settings: {string.Join("; ", differences)}.");
    }

    private static SortedDictionary<string, string> SettingsOf<TContext>(Action<IServiceCollection> register)
        where TContext : DbContext
    {
        var services = new ServiceCollection();
        register(services);
        using ServiceProvider provider = services.BuildServiceProvider();
        using TContext context = provider.GetRequiredService<IDbContextFactory<TContext>>().CreateDbContext();

        // The builder lists every setting, also one that the module leaves at its default.
        var connection = new SqliteConnectionStringBuilder(context.Database.GetConnectionString());
        var settings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            // Set in EF Core, it would win over the timeout of the connection.
            ["EF Core command timeout"] = Describe(context.Database.GetCommandTimeout()),
        };
        foreach (string name in connection.Keys)
        {
            settings.Add(name, Describe(connection[name]));
        }

        return settings;
    }

    private static string Describe(object? value)
    {
        return Convert.ToString(value, CultureInfo.InvariantCulture) is { Length: > 0 } text ? text : "not set";
    }
}
