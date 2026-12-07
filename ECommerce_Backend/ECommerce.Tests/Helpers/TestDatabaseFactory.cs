using ECommerce.Api.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Tests.Helpers;

public sealed class TestDatabaseFactory : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    private TestDatabaseFactory()
    {
    }

    public SqliteConnection Connection => _connection;

    public static async Task<TestDatabaseFactory> CreateAsync()
    {
        var factory = new TestDatabaseFactory();
        await factory._connection.OpenAsync();

        await using var context = factory.CreateContext();
        await context.Database.EnsureCreatedAsync();

        return factory;
    }

    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        return new ApplicationDbContext(options);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
