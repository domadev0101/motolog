using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MotoLog.Modules.History.Storage;

/// <summary>
/// Gives dotnet-ef a context for creating migrations. The app never uses it.
/// </summary>
internal sealed class HistoryContextFactory : IDesignTimeDbContextFactory<HistoryContext>
{
    public HistoryContext CreateDbContext(string[] args)
    {
        // Creating a migration compares models only, so this file is never opened.
        var options = new DbContextOptionsBuilder<HistoryContext>();
        StorageRegistration.UseModuleDatabase(options, "design-time-only.db");
        return new HistoryContext(options.Options);
    }
}
