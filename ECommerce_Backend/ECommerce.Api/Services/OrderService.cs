using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;

namespace ECommerce.Api.Services;

public class OrderService(
    IGenericRepository<Order> orders,
    IGenericRepository<Customer> customers) : IOrderService
{
    public async Task<IReadOnlyList<OrderResponse>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await orders.GetAllAsync(cancellationToken))
        .Select(order => ToResponse(order))
        .ToList();

    public async Task<OrderResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Order {id} was not found.");
        return ToResponse(order);
    }

    public async Task<OrderResponse> CreateAsync(
        OrderRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        await EnsureCustomerExistsAsync(request.CustomerId, cancellationToken);

        var order = new Order { OrderDate = request.OrderDate!.Value, CustomerId = request.CustomerId };
        await orders.AddAsync(order, cancellationToken);
        await orders.SaveChangesAsync(cancellationToken);
        return ToResponse(order);
    }

    public async Task<OrderResponse> UpdateAsync(
        int id,
        OrderRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        var order = await orders.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Order {id} was not found.");
        if (order.UserId.HasValue)
            throw new ConflictException("Checkout orders cannot be edited through the legacy order endpoint.");
        await EnsureCustomerExistsAsync(request.CustomerId, cancellationToken);

        order.OrderDate = request.OrderDate!.Value;
        order.CustomerId = request.CustomerId;
        orders.Update(order);
        await orders.SaveChangesAsync(cancellationToken);
        return ToResponse(order);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Order {id} was not found.");
        if (order.UserId.HasValue)
            throw new ConflictException("Checkout orders must be cancelled through the order cancellation endpoint.");
        orders.Delete(order);
        await orders.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureCustomerExistsAsync(int customerId, CancellationToken cancellationToken)
    {
        if (!await customers.ExistsAsync(customer => customer.CustomerId == customerId, cancellationToken))
        {
            throw new NotFoundException($"Customer {customerId} was not found.");
        }
    }

    private static OrderResponse ToResponse(Order order) =>
        new(order.OrderId, order.OrderDate, order.CustomerId);
}
