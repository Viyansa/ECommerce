using System.Data;
using ECommerce.Api.Data;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Repositories;

public sealed class CartRepository(ApplicationDbContext context) : ICartRepository
{
    public Task<Cart?> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default) =>
        context.Carts
            .Include(cart => cart.Items)
            .ThenInclude(item => item.Product)
            .SingleOrDefaultAsync(cart => cart.UserId == userId, cancellationToken);

    public async Task<Product?> GetProductByIdAsync(
        int productId,
        CancellationToken cancellationToken = default) =>
        await context.Products.FindAsync(new object[] { productId }, cancellationToken);

    public Task AddCartAsync(Cart cart, CancellationToken cancellationToken = default) =>
        context.Carts.AddAsync(cart, cancellationToken).AsTask();

    public Task AddCartItemAsync(CartItem item, CancellationToken cancellationToken = default) =>
        context.CartItems.AddAsync(item, cancellationToken).AsTask();

    public void RemoveCartItem(CartItem item) => context.CartItems.Remove(item);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<Task<TResult>> operation,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var result = await operation();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
