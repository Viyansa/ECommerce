using ECommerce.Api.Data;
using ECommerce.Api.Models;
using ECommerce.Api.Repositories;
using ECommerce.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Tests.Data;

public sealed class ProductSearchRepositoryTests
{
    [Fact]
    public async Task SearchAsync_FiltersByKeywordWithoutLoadingUnmatchedProducts()
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await SeedAsync(database);
        await using var context = database.CreateContext();
        var repository = new ProductSearchRepository(context);

        var (products, totalCount) = await repository.SearchAsync(
            "lamp", null, null, null, false, false, 1, 10);

        Assert.Equal(3, totalCount);
        Assert.All(products, product => Assert.Contains("Lamp", product.ProductName));
    }

    [Fact]
    public async Task SearchAsync_ReturnsEmptyPageWhenNoProductsMatch()
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await SeedAsync(database);
        await using var context = database.CreateContext();
        var repository = new ProductSearchRepository(context);

        var (products, totalCount) = await repository.SearchAsync(
            "missing", null, null, null, false, false, 1, 10);

        Assert.Empty(products);
        Assert.Equal(0, totalCount);
    }

    [Fact]
    public async Task SearchAsync_FiltersByCategoryAndMinimumAndMaximumPrices()
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await SeedAsync(database);
        await using var context = database.CreateContext();
        var repository = new ProductSearchRepository(context);

        var categoryResults = await repository.SearchAsync(
            null, 1, null, null, false, false, 1, 10);
        var minimumResults = await repository.SearchAsync(
            null, null, 30m, null, false, false, 1, 10);
        var maximumResults = await repository.SearchAsync(
            null, null, null, 30m, false, false, 1, 10);
        var rangeResults = await repository.SearchAsync(
            null, 1, 25m, 45m, false, false, 1, 10);

        Assert.Equal(3, categoryResults.TotalCount);
        Assert.All(categoryResults.Products, product => Assert.Equal(1, product.CategoryId));
        Assert.All(minimumResults.Products, product => Assert.True(product.Price >= 30m));
        Assert.All(maximumResults.Products, product => Assert.True(product.Price <= 30m));
        Assert.Equal(new[] { "Table Lamp" },
            rangeResults.Products.Select(product => product.ProductName));
    }

    [Fact]
    public async Task SearchAsync_SortsByNameAndPriceInBothDirections()
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await SeedAsync(database);
        await using var context = database.CreateContext();
        var repository = new ProductSearchRepository(context);

        var byName = await repository.SearchAsync(null, null, null, null, false, false, 1, 10);
        var byPriceAscending = await repository.SearchAsync(null, null, null, null, true, false, 1, 10);
        var byPriceDescending = await repository.SearchAsync(null, null, null, null, true, true, 1, 10);

        Assert.Equal(
            byName.Products.Select(product => product.ProductName).OrderBy(name => name),
            byName.Products.Select(product => product.ProductName));
        Assert.Equal(
            byPriceAscending.Products.Select(product => product.Price).OrderBy(price => price),
            byPriceAscending.Products.Select(product => product.Price));
        Assert.Equal(
            byPriceDescending.Products.Select(product => product.Price).OrderByDescending(price => price),
            byPriceDescending.Products.Select(product => product.Price));
    }

    [Fact]
    public async Task SearchAsync_PaginatesAfterFilteringAndReturnsTotalCount()
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await SeedAsync(database);
        await using var context = database.CreateContext();
        var repository = new ProductSearchRepository(context);

        var (products, totalCount) = await repository.SearchAsync(
            "desk", null, null, null, false, false, 2, 1);

        Assert.Equal(2, totalCount);
        Assert.Equal("Desk Lamp", Assert.Single(products).ProductName);
    }

    private static async Task SeedAsync(TestDatabaseFactory database)
    {
        await using var context = database.CreateContext();
        context.Categories.AddRange(
            new Category { CategoryName = "Lighting" },
            new Category { CategoryName = "Furniture" });
        await context.SaveChangesAsync();

        context.Products.AddRange(
            new Product { ProductName = "Desk Lamp", Price = 20m, Stock = 10, CategoryId = 1 },
            new Product { ProductName = "Table Lamp", Price = 30m, Stock = 10, CategoryId = 1 },
            new Product { ProductName = "Floor Lamp", Price = 50m, Stock = 10, CategoryId = 1 },
            new Product { ProductName = "Desk Chair", Price = 40m, Stock = 10, CategoryId = 2 });
        await context.SaveChangesAsync();
    }
}
