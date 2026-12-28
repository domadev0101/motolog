using Microsoft.EntityFrameworkCore;

namespace MotoLog.Modules.History.Storage;

/// <summary>
/// The module's own tables in the shared database file.
/// </summary>
internal sealed class HistoryContext(DbContextOptions<HistoryContext> options) : DbContext(options)
{
    /// <summary>Starts the name of every table of this module, because all modules share one file.</summary>
    public const string TablePrefix = "History_";

    // Read only through CheckedRead: a damaged value read directly can look like a good one.
    // A new column or table also needs its condition there.
    public DbSet<Visit> Visits => Set<Visit>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new VisitConfiguration());
    }
}
