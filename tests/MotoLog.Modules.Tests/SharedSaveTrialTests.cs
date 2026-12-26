using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using MotoLog.Modules.History;
using MotoLog.Modules.History.Contracts;
using MotoLog.Modules.History.Storage;
using MotoLog.Modules.MotorcycleState;
using MotoLog.Modules.MotorcycleState.Storage;
using Xunit;

namespace MotoLog.Modules.Tests;

// Trial for AT-8, phase 1: can two contexts with different tables save together or not at all?
// Since phase 3 it uses internals of both modules, so it says nothing about AR4 in production.
public sealed class SharedSaveTrialTests : IDisposable
{
    // SQLITE_CONSTRAINT: the database itself refused the row.
    private const int ConstraintViolation = 19;

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("motolog-trial-");

    private string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(_directory.FullName, "trial.db"),
        Pooling = false,
    }.ToString();

    [Fact]
    public async Task BothSaves_WhenCommitted_StoreBoth()
    {
        await CreateTablesAsync();

        await SaveBothAsync(secondName: "Fake second record");

        Assert.Equal(new StoredCounts(First: 1, Second: 1), await CountStoredAsync());
    }

    [Fact]
    public async Task BothSaves_WhenSecondFails_StoreNothing()
    {
        await CreateTablesAsync();

        // A missing required value: the NOT NULL constraint of the table rejects the second save.
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveBothAsync(secondName: null));

        var databaseError = Assert.IsType<SqliteException>(exception.InnerException);
        Assert.Equal(ConstraintViolation, databaseError.SqliteErrorCode);
        Assert.Equal(new StoredCounts(First: 0, Second: 0), await CountStoredAsync());
    }

    public void Dispose()
    {
        _directory.Delete(recursive: true);
    }

    private async Task CreateTablesAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection(ConnectionString);
        await using var first = NewFirstContext(connection);
        await using var second = NewSecondContext(connection);

        await first.Database.EnsureCreatedAsync(cancellationToken);
        // EnsureCreated does nothing once the file has any table.
        await second.GetService<IRelationalDatabaseCreator>().CreateTablesAsync(cancellationToken);
    }

    private async Task SaveBothAsync(string? secondName)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection(ConnectionString);
        await connection.OpenAsync(cancellationToken);
        // Disposing the transaction without a commit rolls it back.
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using var first = NewFirstContext(connection);
        await using var second = NewSecondContext(connection);
        await first.Database.UseTransactionAsync(transaction, cancellationToken);
        await second.Database.UseTransactionAsync(transaction, cancellationToken);

        first.Add(NewFirstRecord());
        await first.SaveChangesAsync(cancellationToken);

        second.Add(new Item(Guid.CreateVersion7(), secondName!));
        await second.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<StoredCounts> CountStoredAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection(ConnectionString);
        await using var first = NewFirstContext(connection);
        await using var second = NewSecondContext(connection);

        return new StoredCounts(
            await first.Set<Visit>().CountAsync(cancellationToken),
            await second.Set<Item>().CountAsync(cancellationToken));
    }

    private static HistoryContext NewFirstContext(SqliteConnection connection)
    {
        return new HistoryContext(new DbContextOptionsBuilder<HistoryContext>().UseSqlite(connection).Options);
    }

    private static MotorcycleStateContext NewSecondContext(SqliteConnection connection)
    {
        return new MotorcycleStateContext(
            new DbContextOptionsBuilder<MotorcycleStateContext>().UseSqlite(connection).Options);
    }

    private static Visit NewFirstRecord()
    {
        JobView[] jobs = [new JobView(Guid.CreateVersion7(), JobKind.Replacement)];
        return Visit.TryRecord(Guid.CreateVersion7(), new DateOnly(2001, 3, 31), 11_111, jobs, out Visit? visit, out string? refusal)
            ? visit
            : throw new InvalidOperationException(refusal);
    }

    private sealed record StoredCounts(int First, int Second);
}
