using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using MotoLog.Modules.History.Storage;
using MotoLog.Modules.MotorcycleState.Storage;
using Xunit;

namespace MotoLog.Modules.Tests;

// AT-41, PD1: a mistake in the code stays visible and is not reported as damaged data.
public sealed class CheckedReadTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("motolog-checked-read-");

    private string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(_directory.FullName, "checked-read.db"),
        Pooling = false,
    }.ToString();

    [Theory]
    [InlineData(1)] // the check query
    [InlineData(2)] // the read itself
    public async Task MistakeInCode_DuringListOfVisits_IsNotReportedAsDamagedData(int failingQuery)
    {
        await using (var context = new HistoryContext(Options<HistoryContext>().Options))
        {
            await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
        }

        var mistake = new InvalidOperationException("Fake mistake in the code.");
        var options = Options<HistoryContext>().AddInterceptors(new FailingQuery(failingQuery, mistake)).Options;
        var visits = new Visits(new Contexts<HistoryContext>(() => new HistoryContext(options)), NullLogger<Visits>.Instance);

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => visits.ListAsync(TestContext.Current.CancellationToken));

        Assert.Same(mistake, thrown);
    }

    [Theory]
    [InlineData(1)] // the check query
    [InlineData(2)] // the read itself
    public async Task MistakeInCode_DuringListOfItems_IsNotReportedAsDamagedData(int failingQuery)
    {
        await using (var context = new MotorcycleStateContext(Options<MotorcycleStateContext>().Options))
        {
            await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
        }

        var mistake = new InvalidOperationException("Fake mistake in the code.");
        var options = Options<MotorcycleStateContext>().AddInterceptors(new FailingQuery(failingQuery, mistake)).Options;
        var items = new ItemList(
            new Contexts<MotorcycleStateContext>(() => new MotorcycleStateContext(options)),
            NullLogger<ItemList>.Instance);

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => items.ListAsync(TestContext.Current.CancellationToken));

        Assert.Same(mistake, thrown);
    }

    public void Dispose()
    {
        _directory.Delete(recursive: true);
    }

    private DbContextOptionsBuilder<TContext> Options<TContext>()
        where TContext : DbContext
    {
        var options = new DbContextOptionsBuilder<TContext>();
        options.UseSqlite(ConnectionString);
        return options;
    }

    private sealed class Contexts<TContext>(Func<TContext> create) : IDbContextFactory<TContext>
        where TContext : DbContext
    {
        public TContext CreateDbContext()
        {
            return create();
        }
    }

    /// <summary>Throws instead of running the query with the given number, counted from 1.</summary>
    private sealed class FailingQuery(int number, Exception mistake) : DbCommandInterceptor
    {
        private int _queries;

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            _queries++;
            return _queries == number ? throw mistake : ValueTask.FromResult(result);
        }
    }
}
