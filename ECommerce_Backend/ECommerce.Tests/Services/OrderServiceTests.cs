using System.Linq.Expressions;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.Tests.Services;

public class OrderServiceTests
{
    private readonly Mock<IGenericRepository<Order>> _orders = new();
    private readonly Mock<IGenericRepository<Customer>> _customers = new();
    private readonly OrderService _service;

    public OrderServiceTests() => _service = new OrderService(_orders.Object, _customers.Object);

    [Fact]
    public async Task CreateAsync_AddsOrderForExistingCustomer()
    {
        var date = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        _customers.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Customer, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _orders.Setup(repository => repository.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .Callback<Order, CancellationToken>((order, _) => order.OrderId = 19)
            .Returns(Task.CompletedTask);

        var result = await _service.CreateAsync(new OrderRequest { OrderDate = date, CustomerId = 7 });

        Assert.Equal(new OrderResponse(19, date, 7), result);
        _orders.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMappedOrders()
    {
        _orders.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Order> { Order() });

        var result = await _service.GetAllAsync();

        Assert.Equal(new OrderResponse(19, Order().OrderDate, 7), Assert.Single(result));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsMappedOrder()
    {
        _orders.Setup(repository => repository.GetByIdAsync(19, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Order());

        var result = await _service.GetByIdAsync(19);

        Assert.Equal(new OrderResponse(19, Order().OrderDate, 7), result);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingOrder()
    {
        var order = Order();
        _orders.Setup(repository => repository.GetByIdAsync(19, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);
        _customers.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Customer, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var updatedDate = DateTime.UtcNow;

        var result = await _service.UpdateAsync(19, new OrderRequest
        {
            OrderDate = updatedDate,
            CustomerId = 8
        });

        Assert.Equal(new OrderResponse(19, updatedDate, 8), result);
        _orders.Verify(repository => repository.Update(order), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DeletesExistingOrder()
    {
        var order = Order();
        _orders.Setup(repository => repository.GetByIdAsync(19, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        await _service.DeleteAsync(19);

        _orders.Verify(repository => repository.Delete(order), Times.Once);
        _orders.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_RejectsUnknownCustomer()
    {
        _customers.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Customer, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(new OrderRequest
        {
            OrderDate = DateTime.UtcNow,
            CustomerId = 999
        }));
    }

    [Fact]
    public async Task GetByIdAsync_ThrowsWhenOrderDoesNotExist()
    {
        _orders.Setup(repository => repository.GetByIdAsync(19, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(19));
    }

    private static Order Order() => new()
    {
        OrderId = 19,
        OrderDate = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
        CustomerId = 7
    };
}
