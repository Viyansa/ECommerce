using ECommerce.Api.Controllers;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ECommerce.Tests.Controllers;

public class CategoriesControllerTests
{
    private readonly Mock<ICategoryService> _service = new();
    private CategoriesController CreateController() => new(_service.Object);

    [Fact]
    public async Task GetAll_ReturnsOkWithCategories()
    {
        IReadOnlyList<CategoryResponse> categories = [new(1, "Books")];
        _service.Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(categories);

        var result = await CreateController().GetAll(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(categories, ok.Value);
    }

    [Fact]
    public async Task GetById_ReturnsOkWithCategory()
    {
        var category = new CategoryResponse(1, "Books");
        _service.Setup(service => service.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(category);

        var result = await CreateController().GetById(1, CancellationToken.None);

        Assert.Same(category, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAction()
    {
        var category = new CategoryResponse(1, "Books");
        _service.Setup(service => service.CreateAsync(It.IsAny<CategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);

        var result = await CreateController().Create(
            new CategoryRequest { CategoryName = "Books" },
            CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(CategoriesController.GetById), created.ActionName);
        Assert.Equal(1, created.RouteValues!["id"]);
        Assert.Same(category, created.Value);
    }

    [Fact]
    public async Task Update_ReturnsOkWithUpdatedCategory()
    {
        var category = new CategoryResponse(1, "Books");
        _service.Setup(service => service.UpdateAsync(
                1, It.IsAny<CategoryRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);

        var result = await CreateController().Update(
            1, new CategoryRequest { CategoryName = "Books" }, CancellationToken.None);

        Assert.Same(category, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent()
    {
        var result = await CreateController().Delete(1, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        _service.Verify(service => service.DeleteAsync(1, It.IsAny<CancellationToken>()), Times.Once);
    }
}
