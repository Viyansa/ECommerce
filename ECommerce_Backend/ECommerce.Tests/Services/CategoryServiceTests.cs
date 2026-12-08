using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.Tests.Services;

public class CategoryServiceTests
{
    private readonly Mock<IGenericRepository<Category>> _repository = new();
    private readonly Mock<IGenericRepository<Product>> _products = new();
    private readonly CategoryService _service;

    public CategoryServiceTests()
    {
        _service = new CategoryService(_repository.Object, _products.Object);
    }

    [Fact]
    public async Task CreateAsync_AddsCategoryAndReturnsResponse()
    {
        var request = new CategoryRequest { CategoryName = "  Books  " };
        var savedCategory = new Category { CategoryId = 7, CategoryName = "Books" };
        _repository.Setup(repository => repository.ExistsAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repository.Setup(repository => repository.AddAsync(It.IsAny<Category>(), It.IsAny<CancellationToken>()))
            .Callback<Category, CancellationToken>((category, _) => category.CategoryId = savedCategory.CategoryId)
            .Returns(Task.CompletedTask);

        var result = await _service.CreateAsync(request);

        Assert.Equal(7, result.CategoryId);
        Assert.Equal("Books", result.CategoryName);
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMappedCategories()
    {
        _repository.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Category> { new() { CategoryId = 1, CategoryName = "Books" } });

        var result = await _service.GetAllAsync();

        Assert.Single(result);
        Assert.Equal("Books", result[0].CategoryName);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingCategory()
    {
        var category = new Category { CategoryId = 2, CategoryName = "Old" };
        _repository.Setup(repository => repository.GetByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);
        _repository.Setup(repository => repository.ExistsAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _service.UpdateAsync(2, new CategoryRequest { CategoryName = "New" });

        Assert.Equal("New", result.CategoryName);
        _repository.Verify(repository => repository.Update(category), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DeletesExistingCategory()
    {
        var category = new Category { CategoryId = 3, CategoryName = "Games" };
        _repository.Setup(repository => repository.GetByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);
        _products.Setup(repository => repository.ExistsAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await _service.DeleteAsync(3);

        _repository.Verify(repository => repository.Delete(category), Times.Once);
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_RejectsCategoryWithProducts()
    {
        var category = new Category { CategoryId = 3, CategoryName = "Games" };
        _repository.Setup(repository => repository.GetByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);
        _products.Setup(repository => repository.ExistsAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.DeleteAsync(3));

        _repository.Verify(repository => repository.Delete(It.IsAny<Category>()), Times.Never);
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateCategoryName()
    {
        _repository.Setup(repository => repository.ExistsAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.CreateAsync(new CategoryRequest { CategoryName = "Books" }));
    }

    [Fact]
    public async Task GetByIdAsync_ThrowsWhenCategoryDoesNotExist()
    {
        _repository.Setup(repository => repository.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(99));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsMappedCategory()
    {
        _repository.Setup(repository => repository.GetByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { CategoryId = 9, CategoryName = "Music" });

        var result = await _service.GetByIdAsync(9);

        Assert.Equal(new CategoryResponse(9, "Music"), result);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsWhenCategoryDoesNotExist()
    {
        _repository.Setup(repository => repository.GetByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateAsync(9, new CategoryRequest { CategoryName = "Music" }));
    }

    [Fact]
    public async Task UpdateAsync_RejectsNameUsedByAnotherCategory()
    {
        var category = new Category { CategoryId = 9, CategoryName = "Music" };
        _repository.Setup(repository => repository.GetByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);
        _repository.Setup(repository => repository.ExistsAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _service.UpdateAsync(9, new CategoryRequest { CategoryName = "Books" }));

        _repository.Verify(repository => repository.Update(It.IsAny<Category>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_ThrowsWhenCategoryDoesNotExist()
    {
        _repository.Setup(repository => repository.GetByIdAsync(9, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Category?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(9));
    }

    [Fact]
    public async Task CreateAsync_RejectsEmptyCategoryName()
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() =>
            _service.CreateAsync(new CategoryRequest { CategoryName = " " }));

        _repository.Verify(repository => repository.AddAsync(
            It.IsAny<Category>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
