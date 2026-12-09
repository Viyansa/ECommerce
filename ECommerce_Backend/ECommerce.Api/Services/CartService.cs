using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;

namespace ECommerce.Api.Services;

public sealed class CartService(ICartRepository carts) : ICartService
{
    public Task<CartResponse> AddItemAsync(
        int userId,
        int productId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        ValidateQuantity(quantity);
        return carts.ExecuteInTransactionAsync(async () =>
        {
            var product = await carts.GetProductByIdAsync(productId, cancellationToken)
                ?? throw new NotFoundException($"Product {productId} was not found.");
            var cart = await carts.GetByUserIdAsync(userId, cancellationToken);
            if (cart is null)
            {
                cart = new Cart { UserId = userId };
                await carts.AddCartAsync(cart, cancellationToken);
            }

            var existingItem = cart.Items.SingleOrDefault(item => item.ProductId == productId);
            var currentQuantity = existingItem?.Quantity ?? 0;
            if (product.Stock == 0 || quantity > product.Stock - currentQuantity)
                throw new BusinessValidationException("The requested quantity exceeds available stock.");

            if (existingItem is null)
            {
                existingItem = new CartItem
                {
                    Cart = cart,
                    Product = product,
                    ProductId = product.ProductId,
                    Quantity = quantity,
                    UnitPrice = product.Price
                };
                cart.Items.Add(existingItem);
                await carts.AddCartItemAsync(existingItem, cancellationToken);
            }
            else
            {
                existingItem.Quantity += quantity;
                existingItem.UnitPrice = product.Price;
            }

            cart.UpdatedAt = DateTimeOffset.UtcNow;
            await carts.SaveChangesAsync(cancellationToken);
            return ToResponse(cart);
        }, cancellationToken);
    }

    public async Task<CartResponse> GetCartAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var cart = await carts.GetByUserIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("The customer's cart was not found.");
        return ToResponse(cart);
    }

    public Task<CartResponse> UpdateItemQuantityAsync(
        int userId,
        int cartItemId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        ValidateQuantity(quantity);
        return carts.ExecuteInTransactionAsync(async () =>
        {
            var cart = await carts.GetByUserIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("The customer's cart was not found.");
            var item = cart.Items.SingleOrDefault(cartItem => cartItem.CartItemId == cartItemId)
                ?? throw new NotFoundException($"Cart item {cartItemId} was not found.");
            var product = item.Product
                ?? throw new InvalidOperationException("The cart item product was not loaded.");
            if (product.Stock < quantity)
                throw new BusinessValidationException("The requested quantity exceeds available stock.");

            item.Quantity = quantity;
            item.UnitPrice = product.Price;
            cart.UpdatedAt = DateTimeOffset.UtcNow;
            await carts.SaveChangesAsync(cancellationToken);
            return ToResponse(cart);
        }, cancellationToken);
    }

    public Task RemoveItemAsync(
        int userId,
        int cartItemId,
        CancellationToken cancellationToken = default) =>
        carts.ExecuteInTransactionAsync(async () =>
        {
            var cart = await carts.GetByUserIdAsync(userId, cancellationToken)
                ?? throw new NotFoundException("The customer's cart was not found.");
            var item = cart.Items.SingleOrDefault(cartItem => cartItem.CartItemId == cartItemId)
                ?? throw new NotFoundException($"Cart item {cartItemId} was not found.");

            carts.RemoveCartItem(item);
            cart.UpdatedAt = DateTimeOffset.UtcNow;
            await carts.SaveChangesAsync(cancellationToken);
            return true;
        }, cancellationToken);

    private static void ValidateQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new BusinessValidationException("Quantity must be greater than zero.");
    }

    private static CartResponse ToResponse(Cart cart)
    {
        var items = cart.Items.Select(item =>
        {
            var product = item.Product
                ?? throw new InvalidOperationException("The cart item product was not loaded.");
            var subtotal = product.Price * item.Quantity;
            return new CartItemResponse(
                item.CartItemId,
                item.ProductId,
                product.ProductName,
                product.Price,
                item.Quantity,
                subtotal);
        }).ToList();

        return new CartResponse(
            cart.CartId,
            cart.CreatedAt,
            cart.UpdatedAt,
            items,
            items.Sum(item => item.Subtotal));
    }
}
