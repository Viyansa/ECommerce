using ECommerce.Api.Controllers;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ECommerce.Tests.Controllers;

public class OrdersControllerTests
{
    private readonly Mock<IOrderService> _service = new();
    private OrdersController CreateController() => new(_service.Object);

    [Fact]
    public async Task GetAll_ReturnsOkWithOrders()
    {
        IReadOnlyList<OrderResponse> orders = [new(1, DateTime.UnixEpoch, 4)];
        _service.Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(orders);

        var result = await CreateController().GetAll(CancellationToken.None);

        Assert.Same(orders, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task GetById_ReturnsOkWithOrder()
    {
        var order = new OrderResponse(1, DateTime.UnixEpoch, 4);
        _service.Setup(service => service.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(order);

        var result = await CreateController().GetById(1, CancellationToken.None);

        Assert.Same(order, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAction()
    {
        var order = new OrderResponse(1, DateTime.UnixEpoch, 4);
        _service.Setup(service => service.CreateAsync(It.IsAny<OrderRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        var result = await CreateController().Create(new OrderRequest(), CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(OrdersController.GetById), created.ActionName);
        Assert.Equal(1, created.RouteValues!["id"]);
        Assert.Same(order, created.Value);
    }

    [Fact]
    public async Task Update_ReturnsOkWithUpdatedOrder()
    {
        var order = new OrderResponse(1, DateTime.UnixEpoch, 4);
        _service.Setup(service => service.UpdateAsync(1, It.IsAny<OrderRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        var result = await CreateController().Update(1, new OrderRequest(), CancellationToken.None);

        Assert.Same(order, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent()
    {
        var result = await CreateController().Delete(1, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        _service.Verify(service => service.DeleteAsync(1, It.IsAny<CancellationToken>()), Times.Once);
    }
}
