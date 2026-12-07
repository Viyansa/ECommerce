using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;

namespace ECommerce.Api.Services;

public class OrderItemService(
    IGenericRepository<OrderItem> orderItems,
    IGenericRepository<Order> orders,
    IGenericRepository<Product> products) : IOrderItemService
{
    public async Task<IReadOnlyList<OrderItemResponse>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await orderItems.GetAllAsync(cancellationToken))
        .Select(orderItem => ToResponse(orderItem))
        .ToList();

    public async Task<OrderItemResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var orderItem = await orderItems.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Order item {id} was not found.");
        return ToResponse(orderItem);
    }

    public async Task<OrderItemResponse> CreateAsync(
        OrderItemRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        await EnsureOrderAndProductExistAsync(request.OrderId, request.ProductId, cancellationToken);

        var orderItem = new OrderItem();
        ApplyRequest(orderItem, request);
        await orderItems.AddAsync(orderItem, cancellationToken);
        await orderItems.SaveChangesAsync(cancellationToken);
        return ToResponse(orderItem);
    }

    public async Task<OrderItemResponse> UpdateAsync(
        int id,
        OrderItemRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        var orderItem = await orderItems.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Order item {id} was not found.");
        await EnsureOrderAndProductExistAsync(request.OrderId, request.ProductId, cancellationToken);

        ApplyRequest(orderItem, request);
        orderItems.Update(orderItem);
        await orderItems.SaveChangesAsync(cancellationToken);
        return ToResponse(orderItem);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var orderItem = await orderItems.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Order item {id} was not found.");
        orderItems.Delete(orderItem);
        await orderItems.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureOrderAndProductExistAsync(
        int orderId,
        int productId,
        CancellationToken cancellationToken)
    {
        if (!await orders.ExistsAsync(order => order.OrderId == orderId, cancellationToken))
        {
            throw new NotFoundException($"Order {orderId} was not found.");
        }

        if (!await products.ExistsAsync(product => product.ProductId == productId, cancellationToken))
        {
            throw new NotFoundException($"Product {productId} was not found.");
        }
    }

    private static void ApplyRequest(OrderItem orderItem, OrderItemRequest request)
    {
        orderItem.Quantity = request.Quantity;
        orderItem.UnitPrice = request.UnitPrice;
        orderItem.OrderId = request.OrderId;
        orderItem.ProductId = request.ProductId;
    }

    private static OrderItemResponse ToResponse(OrderItem orderItem) =>
        new(orderItem.OrderItemId, orderItem.Quantity, orderItem.UnitPrice, orderItem.OrderId, orderItem.ProductId);
}
