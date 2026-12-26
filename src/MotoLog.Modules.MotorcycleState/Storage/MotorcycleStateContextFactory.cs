using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MotoLog.Modules.MotorcycleState.Storage;

/// <summary>
/// Gives dotnet-ef a context for creating migrations. The app never uses it.
/// </summary>
internal sealed class MotorcycleStateContextFactory : IDesignTimeDbContextFactory<MotorcycleStateContext>
{
    public MotorcycleStateContext CreateDbContext(string[] args)
    {
        // Creating a migration compares models only, so this file is never opened.
        var options = new DbContextOptionsBuilder<MotorcycleStateContext>();
        StorageRegistration.UseModuleDatabase(options, "design-time-only.db");
        return new MotorcycleStateContext(options.Options);
    }
}
