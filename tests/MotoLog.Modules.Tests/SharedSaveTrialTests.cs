using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Xunit;

namespace MotoLog.Modules.Tests;

// Trial for AT-8, phase 1: can two contexts with different tables save together or not at all?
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
        await using var first = new FirstContext(connection);
        await using var second = new SecondContext(connection);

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
        await using var first = new FirstContext(connection);
        await using var second = new SecondContext(connection);
        await first.Database.UseTransactionAsync(transaction, cancellationToken);
        await second.Database.UseTransactionAsync(transaction, cancellationToken);

        first.Add(new FirstRecord { Name = "Fake first record" });
        await first.SaveChangesAsync(cancellationToken);

        second.Add(new SecondRecord { Name = secondName! });
        await second.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<StoredCounts> CountStoredAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new SqliteConnection(ConnectionString);
        await using var first = new FirstContext(connection);
        await using var second = new SecondContext(connection);

        return new StoredCounts(
            await first.Set<FirstRecord>().CountAsync(cancellationToken),
            await second.Set<SecondRecord>().CountAsync(cancellationToken));
    }

    private sealed record StoredCounts(int First, int Second);

    private sealed class FirstRecord
    {
        public int Id { get; set; }

        public required string Name { get; set; }
    }

    private sealed class SecondRecord
    {
        public int Id { get; set; }

        public required string Name { get; set; }
    }

    private sealed class FirstContext(SqliteConnection connection) : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite(connection);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<FirstRecord>().ToTable("First_Records");
        }
    }

    private sealed class SecondContext(SqliteConnection connection) : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlite(connection);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SecondRecord>().ToTable("Second_Records");
        }
    }
}
