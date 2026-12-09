using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.Tests.Services;

public sealed class CartServiceTests
{
    private readonly Mock<ICartRepository> _carts = new();
    private readonly CartService _service;

    public CartServiceTests()
    {
        _service = new CartService(_carts.Object);
        _carts.Setup(repository => repository.ExecuteInTransactionAsync(
                It.IsAny<Func<Task<CartResponse>>>(),
                It.IsAny<CancellationToken>()))
            .Returns((Func<Task<CartResponse>> operation, CancellationToken _) => operation());
        _carts.Setup(repository => repository.ExecuteInTransactionAsync(
                It.IsAny<Func<Task<bool>>>(),
                It.IsAny<CancellationToken>()))
            .Returns((Func<Task<bool>> operation, CancellationToken _) => operation());
    }

    [Fact]
    public async Task AddItemAsync_CreatesCartAndUsesCurrentProductPrice()
    {
        var product = CreateProduct(stock: 5, price: 12.50m);
        _carts.Setup(repository => repository.GetProductByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _carts.Setup(repository => repository.GetByUserIdAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart?)null);
        _carts.Setup(repository => repository.AddCartAsync(It.IsAny<Cart>(), It.IsAny<CancellationToken>()))
            .Callback<Cart, CancellationToken>((cart, _) => cart.CartId = 20)
            .Returns(Task.CompletedTask);
        _carts.Setup(repository => repository.AddCartItemAsync(
                It.IsAny<CartItem>(), It.IsAny<CancellationToken>()))
            .Callback<CartItem, CancellationToken>((item, _) => item.CartItemId = 30)
            .Returns(Task.CompletedTask);

        var result = await _service.AddItemAsync(8, 3, 2);

        var item = Assert.Single(result.Items);
        Assert.Equal(20, result.CartId);
        Assert.Equal(12.50m, item.UnitPrice);
        Assert.Equal(25m, item.Subtotal);
        Assert.Equal(25m, result.Total);
        _carts.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddItemAsync_IncrementsAnExistingProductAndRefreshesItsPrice()
    {
        var product = CreateProduct(stock: 5, price: 14m);
        var cart = CreateCart(8, CreateCartItem(product, quantity: 1, unitPrice: 10m));
        _carts.Setup(repository => repository.GetProductByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _carts.Setup(repository => repository.GetByUserIdAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);

        var result = await _service.AddItemAsync(8, 3, 2);

        var item = Assert.Single(result.Items);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(14m, item.UnitPrice);
        Assert.Equal(42m, result.Total);
        _carts.Verify(repository => repository.AddCartItemAsync(
            It.IsAny<CartItem>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetCartAsync_CalculatesEachSubtotalAndTheCartTotal()
    {
        var first = CreateProduct(productId: 3, stock: 5, price: 12.50m);
        var second = CreateProduct(productId: 4, name: "Book", stock: 3, price: 5m);
        var cart = CreateCart(8,
            CreateCartItem(first, quantity: 2, unitPrice: 10m),
            CreateCartItem(second, quantity: 1, unitPrice: 4m));
        _carts.Setup(repository => repository.GetByUserIdAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);

        var result = await _service.GetCartAsync(8);

        Assert.Equal(new[] { 25m, 5m }, result.Items.Select(item => item.Subtotal));
        Assert.Equal(30m, result.Total);
    }

    [Fact]
    public async Task UpdateItemQuantityAsync_ValidatesStockAndRecalculatesTotals()
    {
        var product = CreateProduct(stock: 5, price: 7.25m);
        var cart = CreateCart(8, CreateCartItem(product, quantity: 1, unitPrice: 6m, cartItemId: 30));
        _carts.Setup(repository => repository.GetByUserIdAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);

        var result = await _service.UpdateItemQuantityAsync(8, 30, 4);

        var item = Assert.Single(result.Items);
        Assert.Equal(4, item.Quantity);
        Assert.Equal(7.25m, item.UnitPrice);
        Assert.Equal(29m, result.Total);
    }

    [Fact]
    public async Task RemoveItemAsync_RemovesItemFromOwnedCart()
    {
        var product = CreateProduct(stock: 5, price: 7m);
        var cart = CreateCart(8, CreateCartItem(product, quantity: 1, unitPrice: 7m, cartItemId: 30));
        _carts.Setup(repository => repository.GetByUserIdAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);

        await _service.RemoveItemAsync(8, 30);

        _carts.Verify(repository => repository.RemoveCartItem(
            It.Is<CartItem>(item => item.CartItemId == 30)), Times.Once);
        _carts.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task AddItemAsync_RejectsNonPositiveQuantity(int quantity)
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() => _service.AddItemAsync(8, 3, quantity));

        _carts.Verify(repository => repository.ExecuteInTransactionAsync(
            It.IsAny<Func<Task<CartResponse>>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_RejectsUnavailableProduct()
    {
        _carts.Setup(repository => repository.GetProductByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateProduct(stock: 0));
        _carts.Setup(repository => repository.GetByUserIdAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart?)null);

        await Assert.ThrowsAsync<BusinessValidationException>(() => _service.AddItemAsync(8, 3, 1));
        _carts.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_RejectsInsufficientStock()
    {
        _carts.Setup(repository => repository.GetProductByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateProduct(stock: 2));
        _carts.Setup(repository => repository.GetByUserIdAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart?)null);

        await Assert.ThrowsAsync<BusinessValidationException>(() => _service.AddItemAsync(8, 3, 3));
    }

    [Fact]
    public async Task UpdateItemQuantityAsync_RejectsNegativeQuantity()
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() =>
            _service.UpdateItemQuantityAsync(8, 30, -1));
    }

    [Fact]
    public async Task AddItemAsync_RejectsMissingProduct()
    {
        _carts.Setup(repository => repository.GetProductByIdAsync(3, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.AddItemAsync(8, 3, 1));
    }

    [Fact]
    public async Task GetCartAsync_RejectsMissingCartAndForeignOwner()
    {
        _carts.Setup(repository => repository.GetByUserIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetCartAsync(99));
    }

    [Fact]
    public async Task UpdateItemQuantityAsync_RejectsMissingCartItem()
    {
        _carts.Setup(repository => repository.GetByUserIdAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCart(8));

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateItemQuantityAsync(8, 30, 1));
    }

    [Fact]
    public async Task RemoveItemAsync_RejectsMissingCartItem()
    {
        _carts.Setup(repository => repository.GetByUserIdAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCart(8));

        await Assert.ThrowsAsync<NotFoundException>(() => _service.RemoveItemAsync(8, 30));
    }

    private static Product CreateProduct(
        int productId = 3,
        string name = "Lamp",
        int stock = 10,
        decimal price = 10m) =>
        new()
        {
            ProductId = productId,
            ProductName = name,
            Stock = stock,
            Price = price,
            CategoryId = 1
        };

    private static Cart CreateCart(int userId, params CartItem[] items)
    {
        var cart = new Cart { CartId = 20, UserId = userId };
        foreach (var item in items)
        {
            item.Cart = cart;
            cart.Items.Add(item);
        }
        return cart;
    }

    private static CartItem CreateCartItem(
        Product product,
        int quantity,
        decimal unitPrice,
        int cartItemId = 0) =>
        new()
        {
            CartItemId = cartItemId,
            ProductId = product.ProductId,
            Product = product,
            Quantity = quantity,
            UnitPrice = unitPrice
        };
}
