using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MotoLog.Modules.History.Storage;

internal sealed class VisitConfiguration : IEntityTypeConfiguration<Visit>
{
    private const string VisitId = "VisitId";

    public void Configure(EntityTypeBuilder<Visit> builder)
    {
        builder.ToTable(HistoryContext.TablePrefix + "Visits");
        builder.HasKey(visit => visit.Id);
        builder.Property(visit => visit.Id).ValueGeneratedNever();
        builder.Property(visit => visit.Date).IsRequired();
        builder.Property(visit => visit.OdometerReading).IsRequired();
        builder.OwnsMany(visit => visit.Jobs, ConfigureJobs);
    }

    private static void ConfigureJobs(OwnedNavigationBuilder<Visit, Job> jobs)
    {
        jobs.ToTable(HistoryContext.TablePrefix + "Jobs");
        jobs.WithOwner().HasForeignKey(VisitId);
        jobs.HasKey(VisitId, nameof(Job.Position));
        jobs.Property(job => job.Position).ValueGeneratedNever();
        // Only a value: the item belongs to MotorcycleState, so there is no relation to its table.
        jobs.Property(job => job.ItemId).IsRequired();
        // As text, so that a new order of the kinds in the code cannot change what stored jobs mean.
        jobs.Property(job => job.Kind).HasConversion<string>().IsRequired();
    }
}
