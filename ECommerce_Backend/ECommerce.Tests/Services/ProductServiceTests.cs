using System.Linq.Expressions;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.Tests.Services;

public class ProductServiceTests
{
    private readonly Mock<IGenericRepository<Product>> _products = new();
    private readonly Mock<IGenericRepository<Category>> _categories = new();
    private readonly Mock<IProductSearchRepository> _search = new();
    private readonly ProductService _service;

    public ProductServiceTests() =>
        _service = new ProductService(_products.Object, _categories.Object, _search.Object);

    [Fact]
    public async Task CreateAsync_AddsProductForExistingCategory()
    {
        _categories.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Category, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _products.Setup(repository => repository.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Callback<Product, CancellationToken>((product, _) => product.ProductId = 11)
            .Returns(Task.CompletedTask);

        var result = await _service.CreateAsync(ValidRequest());

        Assert.Equal(new ProductResponse(11, "Lamp", 19.95m, 4, 3), result);
        _products.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMappedProducts()
    {
        _products.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Product> { Product() });

        var result = await _service.GetAllAsync();

        Assert.Equal(new ProductResponse(11, "Lamp", 19.95m, 4, 3), Assert.Single(result));
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsMappedProduct()
    {
        _products.Setup(repository => repository.GetByIdAsync(11, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Product());

        var result = await _service.GetByIdAsync(11);

        Assert.Equal(new ProductResponse(11, "Lamp", 19.95m, 4, 3), result);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingProduct()
    {
        var product = Product();
        _products.Setup(repository => repository.GetByIdAsync(11, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _categories.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Category, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _service.UpdateAsync(11, new ProductRequest
        {
            ProductName = "Desk lamp",
            Price = 25.50m,
            Stock = 8,
            CategoryId = 6
        });

        Assert.Equal(new ProductResponse(11, "Desk lamp", 25.50m, 8, 6), result);
        _products.Verify(repository => repository.Update(product), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_DeletesExistingProduct()
    {
        var product = Product();
        _products.Setup(repository => repository.GetByIdAsync(11, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        await _service.DeleteAsync(11);

        _products.Verify(repository => repository.Delete(product), Times.Once);
        _products.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public async Task CreateAsync_RejectsNonPositivePrice(decimal price)
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() =>
            _service.CreateAsync(new ProductRequest
            {
                ProductName = "Lamp",
                Price = price,
                Stock = 4,
                CategoryId = 3
            }));
    }

    [Fact]
    public async Task CreateAsync_RejectsNegativeStock()
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() =>
            _service.CreateAsync(new ProductRequest
            {
                ProductName = "Lamp",
                Price = 19.95m,
                Stock = -1,
                CategoryId = 3
            }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task CreateAsync_RejectsMissingProductName(string productName)
    {
            await Assert.ThrowsAsync<BusinessValidationException>(() =>
                _service.CreateAsync(new ProductRequest
                {
                    ProductName = productName,
                    Price = 19.95m,
                    Stock = 4,
                    CategoryId = 3
                }));

            _categories.Verify(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Category, bool>>>(),
                It.IsAny<CancellationToken>()), Times.Never);
            _products.Verify(repository => repository.AddAsync(
                It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_RejectsMissingCategory()
    {
        _categories.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Category, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(ValidRequest()));
    }

    [Fact]
    public async Task GetByIdAsync_ThrowsWhenProductDoesNotExist()
    {
        _products.Setup(repository => repository.GetByIdAsync(11, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(11));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task SearchAsync_RejectsInvalidPagination(int pageNumber, int pageSize)
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() =>
            _service.SearchAsync(new ProductSearchRequest
            {
                PageNumber = pageNumber,
                PageSize = pageSize
            }));

        _search.Verify(repository => repository.SearchAsync(
            It.IsAny<string?>(),
            It.IsAny<int?>(),
            It.IsAny<decimal?>(),
            It.IsAny<decimal?>(),
            It.IsAny<bool>(),
            It.IsAny<bool>(),
            It.IsAny<int>(),
            It.IsAny<int>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsWhenProductDoesNotExist()
    {
        _products.Setup(repository => repository.GetByIdAsync(11, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(11, ValidRequest()));
    }

    private static ProductRequest ValidRequest() => new()
    {
        ProductName = "Lamp",
        Price = 19.95m,
        Stock = 4,
        CategoryId = 3
    };

    private static Product Product() => new()
    {
        ProductId = 11,
        ProductName = "Lamp",
        Price = 19.95m,
        Stock = 4,
        CategoryId = 3
    };
}
