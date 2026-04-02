using GastroSpot.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GastroSpot.Tests.Unit.Infrastructure;

/// <summary>
/// Provides an isolated in-memory SQLite <see cref="ApplicationDbContext"/> for unit tests.
/// Each instance opens its own connection, creates the schema (including seed data), and
/// keeps the connection alive until disposed so the in-memory database persists across
/// multiple context instances created during a single test.
/// </summary>
public sealed class TestDbContextFactory : IDbContextFactory<ApplicationDbContext>, IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<ApplicationDbContext> _options;

    public TestDbContextFactory()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        // EnsureCreated runs OnModelCreating, which also calls SeedData.
        using var ctx = new ApplicationDbContext(_options);
        ctx.Database.EnsureCreated();
    }

    public ApplicationDbContext CreateDbContext() => new(_options);

    public Task<ApplicationDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CreateDbContext());

    public void Dispose() => _connection.Dispose();
}
