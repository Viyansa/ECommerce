using ECommerce.Api.Data;
using ECommerce.Api.Models;
using ECommerce.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Tests.Data;

public class ApplicationDbContextTests
{
    [Fact]
    public async Task SaveChanges_RejectsProductWithUnknownCategory()
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await using var context = database.CreateContext();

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
        await using var database = await TestDatabaseFactory.CreateAsync();
        await using var context = database.CreateContext();
        context.Categories.Add(new Category { CategoryName = "Books" });
        await context.SaveChangesAsync();

        context.Categories.Add(new Category { CategoryName = "Books" });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task SaveChanges_EnforcesUniqueCustomerEmail()
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await using var context = database.CreateContext();
        context.Customers.Add(new Customer { CustomerName = "Casey", Email = "casey@example.com" });
        await context.SaveChangesAsync();

        context.Customers.Add(new Customer { CustomerName = "Other", Email = "casey@example.com" });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Theory]
    [InlineData(-1, 2)]
    [InlineData(10, -1)]
    public async Task SaveChanges_EnforcesProductCheckConstraints(decimal price, int stock)
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await using var context = database.CreateContext();
        var category = new Category { CategoryName = "Books" };
        context.Categories.Add(category);
        await context.SaveChangesAsync();
        context.Products.Add(new Product
        {
            ProductName = "Invalid",
            Price = price,
            Stock = stock,
            CategoryId = category.CategoryId
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task SaveChanges_EnforcesPositiveOrderItemQuantity()
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await using var context = database.CreateContext();
        var category = new Category { CategoryName = "Books" };
        var customer = new Customer { CustomerName = "Casey", Email = "casey@example.com" };
        context.AddRange(category, customer);
        await context.SaveChangesAsync();
        var product = new Product { ProductName = "Book", Price = 10, Stock = 1, CategoryId = category.CategoryId };
        var order = new Order { CustomerId = customer.CustomerId, OrderDate = DateTime.UtcNow };
        context.AddRange(product, order);
        await context.SaveChangesAsync();
        context.OrderItems.Add(new OrderItem
        {
            Quantity = 0,
            UnitPrice = 10,
            OrderId = order.OrderId,
            ProductId = product.ProductId
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task SaveChanges_EnforcesRequiredCategoryName()
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await using var context = database.CreateContext();
        context.Categories.Add(new Category { CategoryName = null! });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task SaveChanges_GeneratesKeysAndPersistsRelatedEntities()
    {
        await using var database = await TestDatabaseFactory.CreateAsync();
        await using var context = database.CreateContext();
        var category = new Category { CategoryName = "Books" };
        var customer = new Customer { CustomerName = "Casey", Email = "casey@example.com" };
        context.AddRange(category, customer);
        await context.SaveChangesAsync();

        var product = new Product { ProductName = "Book", Price = 12.34m, Stock = 2, CategoryId = category.CategoryId };
        var order = new Order { CustomerId = customer.CustomerId, OrderDate = DateTime.UtcNow };
        context.AddRange(product, order);
        await context.SaveChangesAsync();
        var item = new OrderItem
        {
            Quantity = 2,
            UnitPrice = 12.34m,
            OrderId = order.OrderId,
            ProductId = product.ProductId
        };
        context.OrderItems.Add(item);
        await context.SaveChangesAsync();

        Assert.All(
            new[] { category.CategoryId, customer.CustomerId, product.ProductId, order.OrderId, item.OrderItemId },
            id => Assert.True(id > 0));
        Assert.Equal(12.34m, (await context.OrderItems.SingleAsync()).UnitPrice);
        Assert.Equal(18, context.Model.FindEntityType(typeof(Product))!
            .FindProperty(nameof(Product.Price))!.GetPrecision());
        Assert.Equal(2, context.Model.FindEntityType(typeof(Product))!
            .FindProperty(nameof(Product.Price))!.GetScale());
        Assert.Equal(18, context.Model.FindEntityType(typeof(OrderItem))!
            .FindProperty(nameof(OrderItem.UnitPrice))!.GetPrecision());
        Assert.Equal(2, context.Model.FindEntityType(typeof(OrderItem))!
            .FindProperty(nameof(OrderItem.UnitPrice))!.GetScale());
    }
}
