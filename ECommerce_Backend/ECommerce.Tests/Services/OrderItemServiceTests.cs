using System.Linq.Expressions;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.Tests.Services;

public class OrderItemServiceTests
{
    private readonly Mock<IGenericRepository<OrderItem>> _orderItems = new();
    private readonly Mock<IGenericRepository<Order>> _orders = new();
    private readonly Mock<IGenericRepository<Product>> _products = new();
    private readonly OrderItemService _service;

    public OrderItemServiceTests() =>
        _service = new OrderItemService(_orderItems.Object, _orders.Object, _products.Object);

    [Fact]
    public async Task CreateAsync_AddsOrderItemForExistingOrderAndProduct()
    {
        SetupRelatedEntitiesExist();
        _orderItems.Setup(repository => repository.AddAsync(
                It.IsAny<OrderItem>(),
                It.IsAny<CancellationToken>()))
            .Callback<OrderItem, CancellationToken>((item, _) => item.OrderItemId = 23)
            .Returns(Task.CompletedTask);

        var result = await _service.CreateAsync(ValidRequest());

        Assert.Equal(new OrderItemResponse(23, 2, 8.25m, 19, 11), result);
        _orderItems.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMappedOrderItems()
    {
        _orderItems.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<OrderItem> { OrderItem() });

        var result = await _service.GetAllAsync();

        Assert.Equal(new OrderItemResponse(23, 2, 8.25m, 19, 11), Assert.Single(result));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsMappedOrderItem()
    {
        _orderItems.Setup(repository => repository.GetByIdAsync(23, It.IsAny<CancellationToken>()))
            .ReturnsAsync(OrderItem());

        var result = await _service.GetByIdAsync(23);

        Assert.Equal(new OrderItemResponse(23, 2, 8.25m, 19, 11), result);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingOrderItem()
    {
        var item = OrderItem();
        SetupRelatedEntitiesExist();
        _orderItems.Setup(repository => repository.GetByIdAsync(23, It.IsAny<CancellationToken>()))
            .ReturnsAsync(item);

        var result = await _service.UpdateAsync(23, new OrderItemRequest
        {
            Quantity = 5,
            UnitPrice = 10.50m,
            OrderId = 20,
            ProductId = 12
        });

        Assert.Equal(new OrderItemResponse(23, 5, 10.50m, 20, 12), result);
        _orderItems.Verify(repository => repository.Update(item), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DeletesExistingOrderItem()
    {
        var item = OrderItem();
        _orderItems.Setup(repository => repository.GetByIdAsync(23, It.IsAny<CancellationToken>()))
            .ReturnsAsync(item);

        await _service.DeleteAsync(23);

        _orderItems.Verify(repository => repository.Delete(item), Times.Once);
        _orderItems.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateAsync_RejectsNonPositiveQuantity(int quantity)
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() =>
            _service.CreateAsync(new OrderItemRequest
            {
                Quantity = quantity,
                UnitPrice = 8.25m,
                OrderId = 19,
                ProductId = 11
            }));
    }

    [Fact]
    public async Task CreateAsync_RejectsUnknownOrder()
    {
        _orders.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(ValidRequest()));
    }

    [Fact]
    public async Task CreateAsync_RejectsUnknownProduct()
    {
        _orders.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _products.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Product, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(ValidRequest()));
    }

    [Fact]
    public async Task GetByIdAsync_ThrowsWhenOrderItemDoesNotExist()
    {
        _orderItems.Setup(repository => repository.GetByIdAsync(23, It.IsAny<CancellationToken>()))
            .ReturnsAsync((OrderItem?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(23));
    }

    private void SetupRelatedEntitiesExist()
    {
        _orders.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Order, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _products.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Product, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    private static OrderItemRequest ValidRequest() => new()
    {
        Quantity = 2,
        UnitPrice = 8.25m,
        OrderId = 19,
        ProductId = 11
    };

    private static OrderItem OrderItem() => new()
    {
        OrderItemId = 23,
        Quantity = 2,
        UnitPrice = 8.25m,
        OrderId = 19,
        ProductId = 11
    };
}
