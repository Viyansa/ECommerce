using ECommerce.Api.Controllers;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ECommerce.Tests.Controllers;

public class OrderItemsControllerTests
{
    private readonly Mock<IOrderItemService> _service = new();
    private OrderItemsController CreateController() => new(_service.Object);

    [Fact]
    public async Task GetAll_ReturnsOkWithOrderItems()
    {
        IReadOnlyList<OrderItemResponse> items = [new(1, 2, 4.5m, 3, 5)];
        _service.Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(items);

        var result = await CreateController().GetAll(CancellationToken.None);

        Assert.Same(items, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task GetById_ReturnsOkWithOrderItem()
    {
        var item = new OrderItemResponse(1, 2, 4.5m, 3, 5);
        _service.Setup(service => service.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        var result = await CreateController().GetById(1, CancellationToken.None);

        Assert.Same(item, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAction()
    {
        var item = new OrderItemResponse(1, 2, 4.5m, 3, 5);
        _service.Setup(service => service.CreateAsync(It.IsAny<OrderItemRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(item);

        var result = await CreateController().Create(new OrderItemRequest(), CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(OrderItemsController.GetById), created.ActionName);
        Assert.Equal(1, created.RouteValues!["id"]);
        Assert.Same(item, created.Value);
    }

    [Fact]
    public async Task Update_ReturnsOkWithUpdatedOrderItem()
    {
        var item = new OrderItemResponse(1, 2, 4.5m, 3, 5);
        _service.Setup(service => service.UpdateAsync(
                1, It.IsAny<OrderItemRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(item);

        var result = await CreateController().Update(1, new OrderItemRequest(), CancellationToken.None);

        Assert.Same(item, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent()
    {
        var result = await CreateController().Delete(1, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        _service.Verify(service => service.DeleteAsync(1, It.IsAny<CancellationToken>()), Times.Once);
    }
}
