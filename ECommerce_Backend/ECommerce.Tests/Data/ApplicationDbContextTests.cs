using ECommerce.Api.Data;
using ECommerce.Api.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Tests.Data;

public class ApplicationDbContextTests
{
    [Fact]
    public async Task SaveChanges_RejectsProductWithUnknownCategory()
    {
        await using var connection = await CreateOpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        context.Products.Add(new Product
        {
            ProductName = "Uncategorized",
            Price = 1,
            Stock = 1,
            CategoryId = 999
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task SaveChanges_EnforcesUniqueCategoryName()
    {
        await using var connection = await CreateOpenConnectionAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();
        context.Categories.Add(new Category { CategoryName = "Books" });
        await context.SaveChangesAsync();

        context.Categories.Add(new Category { CategoryName = "Books" });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    private static ApplicationDbContext CreateContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task<SqliteConnection> CreateOpenConnectionAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        return connection;
    }
}
