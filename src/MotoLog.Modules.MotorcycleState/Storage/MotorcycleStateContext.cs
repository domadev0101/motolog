using Microsoft.EntityFrameworkCore;

namespace MotoLog.Modules.MotorcycleState.Storage;

/// <summary>
/// The module's own tables in the shared database file.
/// </summary>
internal sealed class MotorcycleStateContext(DbContextOptions<MotorcycleStateContext> options) : DbContext(options)
{
    /// <summary>Starts the name of every table of this module, because all modules share one file.</summary>
    public const string TablePrefix = "MotorcycleState_";

    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ItemConfiguration());
    }
}
