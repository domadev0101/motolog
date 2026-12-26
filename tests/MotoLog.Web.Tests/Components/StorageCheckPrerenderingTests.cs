using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MotoLog.Modules.History.Contracts;
using MotoLog.Modules.MotorcycleState.Contracts;
using MotoLog.Web.Components.Pages;
using Xunit;

namespace MotoLog.Web.Tests.Components;

// Helper test of the Coder: the start of the page runs twice, before and after the connection, and must save nothing.
public sealed class StorageCheckPrerenderingTests : BunitContext
{
    [Theory]
    [InlineData("Static", false)]
    [InlineData("Server", true)]
    public void Start_OnlyReads(string renderer, bool isInteractive)
    {
        var records = new CountingRecords();
        Services.AddSingleton<IItemList>(records);
        Services.AddSingleton<IVisits>(records);
        SetRendererInfo(new RendererInfo(renderer, isInteractive));

        var cut = Render<StorageCheckRecords>(parameters => parameters.Add(page => page.DatabasePath, "/fake-folder/fake.db"));

        Assert.Equal(0, records.Saves);
        Assert.Equal(2, records.Reads);
        Assert.Contains("No items yet", cut.Markup, StringComparison.Ordinal);
        // Before the connection a click would be lost, so the button must not look usable.
        Assert.Equal(!isInteractive, cut.Find("button").HasAttribute("disabled"));
    }

    private sealed class CountingRecords : IItemList, IVisits
    {
        public int Saves { get; private set; }

        public int Reads { get; private set; }

        public Task<ItemSaveResult> AddAsync(string name, CancellationToken cancellationToken = default)
        {
            Saves++;
            return Task.FromResult<ItemSaveResult>(new ItemSaveResult.Saved(Guid.NewGuid()));
        }

        public Task<VisitSaveResult> RecordAsync(
            DateOnly date,
            int odometerReading,
            IReadOnlyList<JobView> jobs,
            CancellationToken cancellationToken = default)
        {
            Saves++;
            return Task.FromResult<VisitSaveResult>(new VisitSaveResult.Saved(Guid.NewGuid()));
        }

        Task<ItemListResult> IItemList.ListAsync(CancellationToken cancellationToken)
        {
            Reads++;
            return Task.FromResult<ItemListResult>(new ItemListResult.Read([]));
        }

        Task<VisitListResult> IVisits.ListAsync(CancellationToken cancellationToken)
        {
            Reads++;
            return Task.FromResult<VisitListResult>(new VisitListResult.Read([]));
        }
    }
}
