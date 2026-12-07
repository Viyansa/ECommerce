using ECommerce.Api.Controllers;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ECommerce.Tests.Controllers;

public class ProductsControllerTests
{
    private readonly Mock<IProductService> _service = new();
    private ProductsController CreateController() => new(_service.Object);

    [Fact]
    public async Task GetAll_ReturnsOkWithProducts()
    {
        IReadOnlyList<ProductResponse> products = [new(1, "Lamp", 10m, 2, 3)];
        _service.Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(products);

        var result = await CreateController().GetAll(CancellationToken.None);

        Assert.Same(products, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task GetById_ReturnsOkWithProduct()
    {
        var product = new ProductResponse(1, "Lamp", 10m, 2, 3);
        _service.Setup(service => service.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(product);

        var result = await CreateController().GetById(1, CancellationToken.None);

        Assert.Same(product, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAction()
    {
        var product = new ProductResponse(1, "Lamp", 10m, 2, 3);
        _service.Setup(service => service.CreateAsync(It.IsAny<ProductRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        var result = await CreateController().Create(new ProductRequest(), CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(ProductsController.GetById), created.ActionName);
        Assert.Equal(1, created.RouteValues!["id"]);
        Assert.Same(product, created.Value);
    }

    [Fact]
    public async Task Update_ReturnsOkWithUpdatedProduct()
    {
        var product = new ProductResponse(1, "Lamp", 10m, 2, 3);
        _service.Setup(service => service.UpdateAsync(
                1, It.IsAny<ProductRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        var result = await CreateController().Update(1, new ProductRequest(), CancellationToken.None);

        Assert.Same(product, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent()
    {
        var result = await CreateController().Delete(1, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        _service.Verify(service => service.DeleteAsync(1, It.IsAny<CancellationToken>()), Times.Once);
    }
}
