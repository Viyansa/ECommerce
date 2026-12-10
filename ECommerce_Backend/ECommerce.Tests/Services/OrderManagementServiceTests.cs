using ECommerce.Api.Data;
using ECommerce.Api.DTOs;
using ECommerce.Api.Models;
using ECommerce.Api.Services;
using ECommerce.Tests.Helpers;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Tests.Services;

public class OrderManagementServiceTests
{
    [Fact]
    public async Task Checkout_CapturesPriceAndDecrementsStock()
    {
        await using var database = await SeedCartAsync(stock: 5, quantity: 2);
        int userId;
        int productId;
        int cartId;
        await using (var context = database.CreateContext())
        {
            userId = await context.Users.Select(user => user.UserId).SingleAsync();
            productId = await context.Products.Select(product => product.ProductId).SingleAsync();
            cartId = await context.Carts.Select(cart => cart.CartId).SingleAsync();
            var order = await new OrderManagementService(context).CheckoutAsync(
                userId,
                new CheckoutRequest { DeliveryAddress = "12 Main Street" });

            Assert.Equal(25m, order.TotalAmount);
            Assert.Equal(OrderStatuses.Pending, order.OrderStatus);
            var item = Assert.Single(order.Items);
            Assert.Equal(12.50m, item.UnitPrice);
            Assert.Equal("Order product", item.ProductName);
            Assert.Equal(2, item.Quantity);
            Assert.True(item.OrderItemId > 0);
        }

        await using (var context = database.CreateContext())
        {
            var product = await context.Products.SingleAsync(item => item.ProductId == productId);
            var cart = await context.Carts.Include(item => item.Items)
                .SingleAsync(item => item.CartId == cartId);
            Assert.Equal(3, product.Stock);
            Assert.Empty(cart.Items);

            product.Price = 20m;
            await context.SaveChangesAsync();
            var historicalOrder = await new OrderManagementService(context).GetHistoryAsync(userId);
            Assert.Equal(12.50m, Assert.Single(Assert.Single(historicalOrder).Items).UnitPrice);
            Assert.Equal(25m, Assert.Single(historicalOrder).TotalAmount);
        }
    }

    [Fact]
    public async Task Checkout_RejectsEmptyCart()
    {
        await using var database = await SeedEmptyCartAsync();
        await using var context = database.CreateContext();
        var userId = await context.Users.Select(user => user.UserId).SingleAsync();

        await Assert.ThrowsAsync<BusinessValidationException>(() =>
            new OrderManagementService(context).CheckoutAsync(
                userId,
                new CheckoutRequest { DeliveryAddress = "12 Main Street" }));
    }

    [Fact]
    public async Task Checkout_RejectsInsufficientStock()
    {
        await using var database = await SeedCartAsync(stock: 1, quantity: 2);
        await using var context = database.CreateContext();
        var userId = await context.Users.Select(user => user.UserId).SingleAsync();

        await Assert.ThrowsAsync<BusinessValidationException>(() =>
            new OrderManagementService(context).CheckoutAsync(
                userId,
                new CheckoutRequest { DeliveryAddress = "12 Main Street" }));
        Assert.Equal(0, await context.Orders.CountAsync());
    }

    [Fact]
    public async Task Checkout_OrderInsertFailureRollsBackStockAndCart()
    {
        await using var database = await SeedCartAsync(stock: 5, quantity: 2);
        int userId;
        await using (var context = database.CreateContext())
        {
            userId = await context.Users.Select(user => user.UserId).SingleAsync();
            await context.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER FailOrderInsert BEFORE INSERT ON Orders BEGIN SELECT RAISE(ABORT, 'forced insert failure'); END;");
        }

        await using (var context = database.CreateContext())
        {
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                new OrderManagementService(context).CheckoutAsync(
                    userId,
                    new CheckoutRequest { DeliveryAddress = "12 Main Street" }));
        }

        await using (var context = database.CreateContext())
        {
            Assert.Equal(5, await context.Products.Select(product => product.Stock).SingleAsync());
            Assert.Equal(1, await context.CartItems.CountAsync());
            Assert.Equal(0, await context.Orders.CountAsync());
            Assert.Equal(0, await context.Customers.CountAsync());
        }
    }

    [Fact]
    public async Task Checkout_StockUpdateFailureRollsBackOrder()
    {
        await using var database = await SeedCartAsync(stock: 5, quantity: 2);
        int userId;
        await using (var context = database.CreateContext())
        {
            userId = await context.Users.Select(user => user.UserId).SingleAsync();
            await context.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER FailStockUpdate BEFORE UPDATE OF Stock ON Products BEGIN SELECT RAISE(ABORT, 'forced stock failure'); END;");
        }

        await using (var context = database.CreateContext())
        {
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                new OrderManagementService(context).CheckoutAsync(
                    userId,
                    new CheckoutRequest { DeliveryAddress = "12 Main Street" }));
        }

        await using (var context = database.CreateContext())
        {
            Assert.Equal(5, await context.Products.Select(product => product.Stock).SingleAsync());
            Assert.Equal(1, await context.CartItems.CountAsync());
            Assert.Equal(0, await context.Orders.CountAsync());
        }
    }

    [Fact]
    public async Task Payment_SuccessAndSimulatedFailureUpdateOrderAndRecordAttempts()
    {
        await using var database = await SeedCartAsync(stock: 5, quantity: 2);
        await using var context = database.CreateContext();
        var userId = await context.Users.Select(user => user.UserId).SingleAsync();
        var service = new OrderManagementService(context);
        var order = await service.CheckoutAsync(
            userId,
            new CheckoutRequest { DeliveryAddress = "12 Main Street" });

        var failure = await service.ProcessPaymentAsync(
            userId,
            order.OrderId,
            new PaymentRequest { PaymentMethod = "card", Amount = 25m, SimulateFailure = true });
        Assert.Equal(PaymentStatuses.Failed, failure.PaymentStatus);
        Assert.Equal(OrderStatuses.PaymentFailed, (await service.GetOrderAsync(userId, order.OrderId)).OrderStatus);

        var success = await service.ProcessPaymentAsync(
            userId,
            order.OrderId,
            new PaymentRequest { PaymentMethod = "UPI", Amount = 25m });
        var paidOrder = await service.GetOrderAsync(userId, order.OrderId);
        Assert.Equal(PaymentStatuses.Succeeded, success.PaymentStatus);
        Assert.Equal(OrderStatuses.Paid, paidOrder.OrderStatus);
        Assert.Equal(2, paidOrder.Payments.Count);
    }

    [Fact]
    public async Task Payment_RejectsInvalidAmountAndMethod()
    {
        await using var database = await SeedCartAsync(stock: 5, quantity: 2);
        await using var context = database.CreateContext();
        var userId = await context.Users.Select(user => user.UserId).SingleAsync();
        var service = new OrderManagementService(context);
        var order = await service.CheckoutAsync(
            userId,
            new CheckoutRequest { DeliveryAddress = "12 Main Street" });

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.ProcessPaymentAsync(
            userId,
            order.OrderId,
            new PaymentRequest { PaymentMethod = "Card", Amount = 24m }));
        await Assert.ThrowsAsync<BusinessValidationException>(() => service.ProcessPaymentAsync(
            userId,
            order.OrderId,
            new PaymentRequest { PaymentMethod = "Bitcoin", Amount = 25m }));
        Assert.Empty((await service.GetOrderAsync(userId, order.OrderId)).Payments);
    }

    [Fact]
    public async Task OrderHistory_IsOwnedAndCancellationRefundsAndRestoresStock()
    {
        await using var database = await SeedCartAsync(stock: 5, quantity: 2);
        int userId;
        int otherUserId;
        int productId;
        int orderId;
        await using (var context = database.CreateContext())
        {
            userId = await context.Users.Select(user => user.UserId).SingleAsync();
            var otherUser = new User
            {
                Name = "Another customer",
                Email = "other@example.com",
                PasswordHash = "test-hash"
            };
            context.Users.Add(otherUser);
            await context.SaveChangesAsync();
            otherUserId = otherUser.UserId;
            productId = await context.Products.Select(product => product.ProductId).SingleAsync();
            var order = await new OrderManagementService(context).CheckoutAsync(
                userId,
                new CheckoutRequest { DeliveryAddress = "12 Main Street" });
            orderId = order.OrderId;
        }

        await using (var context = database.CreateContext())
        {
            var service = new OrderManagementService(context);
            await Assert.ThrowsAsync<NotFoundException>(() => service.GetOrderAsync(otherUserId, orderId));
            await service.ProcessPaymentAsync(
                userId,
                orderId,
                new PaymentRequest { PaymentMethod = "Card", Amount = 25m });

            var cancelled = await service.CancelAsync(userId, orderId);
            Assert.Equal(OrderStatuses.Cancelled, cancelled.OrderStatus);
            Assert.Equal(PaymentStatuses.Refunded, Assert.Single(cancelled.Payments).PaymentStatus);
            Assert.Equal(5, await context.Products
                .Where(product => product.ProductId == productId)
                .Select(product => product.Stock)
                .SingleAsync());
        }
    }

    [Fact]
    public async Task Cancellation_RejectsIneligibleStatus()
    {
        await using var database = await SeedCartAsync(stock: 5, quantity: 2);
        await using var context = database.CreateContext();
        var userId = await context.Users.Select(user => user.UserId).SingleAsync();
        var order = await new OrderManagementService(context).CheckoutAsync(
            userId,
            new CheckoutRequest { DeliveryAddress = "12 Main Street" });
        var storedOrder = await context.Orders.SingleAsync();
        storedOrder.OrderStatus = OrderStatuses.Shipped;
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<ConflictException>(() =>
            new OrderManagementService(context).CancelAsync(userId, order.OrderId));
        Assert.Equal(3, await context.Products.Select(product => product.Stock).SingleAsync());
    }

    [Fact]
    public async Task StatusManagement_EnforcesOperationalTransitions()
    {
        await using var database = await SeedCartAsync(stock: 5, quantity: 2);
        await using var context = database.CreateContext();
        var userId = await context.Users.Select(user => user.UserId).SingleAsync();
        var service = new OrderManagementService(context);
        var order = await service.CheckoutAsync(
            userId,
            new CheckoutRequest { DeliveryAddress = "12 Main Street" });

        await Assert.ThrowsAsync<ConflictException>(() => service.UpdateStatusAsync(
            order.OrderId,
            new OrderStatusRequest { Status = OrderStatuses.Shipped }));
        await service.ProcessPaymentAsync(
            userId,
            order.OrderId,
            new PaymentRequest { PaymentMethod = "Card", Amount = 25m });

        Assert.Equal(OrderStatuses.Processing, (await service.UpdateStatusAsync(
            order.OrderId,
            new OrderStatusRequest { Status = OrderStatuses.Processing })).OrderStatus);
        Assert.Equal(OrderStatuses.Shipped, (await service.UpdateStatusAsync(
            order.OrderId,
            new OrderStatusRequest { Status = OrderStatuses.Shipped })).OrderStatus);
        Assert.Equal(OrderStatuses.Delivered, (await service.UpdateStatusAsync(
            order.OrderId,
            new OrderStatusRequest { Status = OrderStatuses.Delivered })).OrderStatus);
        await Assert.ThrowsAsync<ConflictException>(() => service.UpdateStatusAsync(
            order.OrderId,
            new OrderStatusRequest { Status = OrderStatuses.Cancelled }));
    }

    private static async Task<TestDatabaseFactory> SeedCartAsync(int stock, int quantity)
    {
        var database = await TestDatabaseFactory.CreateAsync();
        await using var context = database.CreateContext();
        var user = new User
        {
            Name = "Order customer",
            Email = "customer@example.com",
            PasswordHash = "test-hash"
        };
        var category = new Category { CategoryName = "Order category" };
        context.AddRange(user, category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            ProductName = "Order product",
            Price = 12.50m,
            Stock = stock,
            CategoryId = category.CategoryId
        };
        var cart = new Cart { UserId = user.UserId };
        context.AddRange(product, cart);
        await context.SaveChangesAsync();
        context.CartItems.Add(new CartItem
        {
            CartId = cart.CartId,
            ProductId = product.ProductId,
            Quantity = quantity,
            UnitPrice = product.Price
        });
        await context.SaveChangesAsync();
        return database;
    }

    private static async Task<TestDatabaseFactory> SeedEmptyCartAsync()
    {
        var database = await TestDatabaseFactory.CreateAsync();
        await using var context = database.CreateContext();
        var user = new User
        {
            Name = "Empty cart customer",
            Email = "empty@example.com",
            PasswordHash = "test-hash"
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        context.Carts.Add(new Cart { UserId = user.UserId });
        await context.SaveChangesAsync();
        return database;
    }
}
