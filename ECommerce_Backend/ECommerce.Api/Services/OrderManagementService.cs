using System.Data;
using ECommerce.Api.Data;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Services;

public sealed class OrderManagementService(ApplicationDbContext context) : IOrderManagementService
{
    private const decimal MaximumAmount = 9_999_999_999_999_999m;
    private static readonly string[] SupportedPaymentMethods =
        ["Card", "UPI", "BankTransfer", "CashOnDelivery"];

    public Task<OrderDetailsResponse> CheckoutAsync(
        int userId,
        CheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        return ExecuteTransactionAsync(async () =>
        {
            var cart = await context.Carts
                .Include(candidate => candidate.Items)
                .ThenInclude(item => item.Product)
                .SingleOrDefaultAsync(candidate => candidate.UserId == userId, cancellationToken)
                ?? throw new BusinessValidationException("Cannot check out an empty cart.");

            if (cart.Items.Count == 0)
                throw new BusinessValidationException("Cannot check out an empty cart.");

            var user = await context.Users.SingleOrDefaultAsync(
                candidate => candidate.UserId == userId,
                cancellationToken);
            if (user is null)
                throw new NotFoundException("The authenticated customer was not found.");

            var customer = await context.Customers.SingleOrDefaultAsync(
                candidate => candidate.Email.ToLower() == user.Email.ToLower(),
                cancellationToken);
            if (customer is null)
            {
                customer = new Customer { CustomerName = user.Name, Email = user.Email };
                context.Customers.Add(customer);
            }

            var order = new Order
            {
                UserId = userId,
                Customer = customer,
                OrderDate = DateTime.UtcNow,
                OrderStatus = OrderStatuses.Pending,
                DeliveryAddress = request.DeliveryAddress.Trim()
            };

            decimal total = 0;
            foreach (var cartItem in cart.Items)
            {
                if (cartItem.Quantity <= 0)
                    throw new BusinessValidationException("Cart item quantities must be greater than zero.");
                var product = cartItem.Product
                    ?? throw new NotFoundException($"Product {cartItem.ProductId} was not found.");
                if (product.Price <= 0)
                    throw new BusinessValidationException($"Product {product.ProductId} has an invalid price.");
                if (product.Stock < cartItem.Quantity)
                    throw new BusinessValidationException(
                        $"Insufficient stock for product {product.ProductId}.");

                decimal subtotal;
                try
                {
                    subtotal = checked(product.Price * cartItem.Quantity);
                    total = checked(total + subtotal);
                }
                catch (OverflowException)
                {
                    throw new BusinessValidationException("The order total exceeds the supported amount.");
                }
                if (total > MaximumAmount)
                    throw new BusinessValidationException("The order total exceeds the supported amount.");

                product.Stock -= cartItem.Quantity;
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = cartItem.Quantity,
                    UnitPrice = product.Price
                });
            }

            order.TotalAmount = total;
            context.Orders.Add(order);
            context.CartItems.RemoveRange(cart.Items);
            await context.SaveChangesAsync(cancellationToken);

            return ToResponse(order);
        }, cancellationToken);
    }

    public async Task<IReadOnlyList<OrderDetailsResponse>> GetHistoryAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var orders = await context.Orders
            .AsNoTracking()
            .Where(order => order.UserId == userId)
            .Include(order => order.OrderItems)
            .ThenInclude(item => item.Product)
            .Include(order => order.Payments)
            .OrderByDescending(order => order.OrderDate)
            .ToListAsync(cancellationToken);
        return orders.Select(ToResponse).ToList();
    }

    public async Task<OrderDetailsResponse> GetOrderAsync(
        int userId,
        int orderId,
        CancellationToken cancellationToken = default)
    {
        var order = await GetOwnedOrderAsync(userId, orderId, cancellationToken);
        return ToResponse(order);
    }

    public Task<PaymentResponse> ProcessPaymentAsync(
        int userId,
        int orderId,
        PaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        var paymentMethod = SupportedPaymentMethods.FirstOrDefault(
            method => string.Equals(method, request.PaymentMethod.Trim(), StringComparison.OrdinalIgnoreCase));
        if (paymentMethod is null)
            throw new BusinessValidationException("Payment method must be Card, UPI, BankTransfer, or CashOnDelivery.");

        return ExecuteTransactionAsync(async () =>
        {
            var order = await GetOwnedOrderAsync(userId, orderId, cancellationToken);
            if (order.OrderStatus is not (OrderStatuses.Pending or OrderStatuses.PaymentFailed))
                throw new ConflictException("This order is not eligible for another payment attempt.");
            if (request.Amount != order.TotalAmount)
                throw new BusinessValidationException("Payment amount must exactly match the order total.");

            var payment = new Payment
            {
                Order = order,
                PaymentMethod = paymentMethod,
                Amount = request.Amount,
                PaymentStatus = request.SimulateFailure
                    ? PaymentStatuses.Failed
                    : PaymentStatuses.Succeeded
            };
            order.Payments.Add(payment);
            order.OrderStatus = request.SimulateFailure
                ? OrderStatuses.PaymentFailed
                : OrderStatuses.Paid;

            await context.SaveChangesAsync(cancellationToken);
            return ToPaymentResponse(payment);
        }, cancellationToken);
    }

    public Task<OrderDetailsResponse> CancelAsync(
        int userId,
        int orderId,
        CancellationToken cancellationToken = default) =>
        ExecuteTransactionAsync(async () =>
        {
            var order = await GetOwnedOrderAsync(userId, orderId, cancellationToken);
            if (order.OrderStatus is not
                (OrderStatuses.Pending or OrderStatuses.PaymentFailed or OrderStatuses.Paid))
            {
                throw new ConflictException("This order can no longer be cancelled.");
            }

            foreach (var item in order.OrderItems)
            {
                var product = await context.Products.SingleOrDefaultAsync(
                    candidate => candidate.ProductId == item.ProductId,
                    cancellationToken)
                    ?? throw new NotFoundException($"Product {item.ProductId} was not found.");
                try
                {
                    product.Stock = checked(product.Stock + item.Quantity);
                }
                catch (OverflowException)
                {
                    throw new BusinessValidationException("Restoring this order would exceed available stock.");
                }
            }

            foreach (var payment in order.Payments.Where(
                         payment => payment.PaymentStatus == PaymentStatuses.Succeeded))
            {
                payment.PaymentStatus = PaymentStatuses.Refunded;
            }

            order.OrderStatus = OrderStatuses.Cancelled;
            await context.SaveChangesAsync(cancellationToken);
            return ToResponse(order);
        }, cancellationToken);

    public Task<OrderDetailsResponse> UpdateStatusAsync(
        int orderId,
        OrderStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        return ExecuteTransactionAsync(async () =>
        {
            var order = await context.Orders
                .Include(candidate => candidate.OrderItems)
                .ThenInclude(item => item.Product)
                .Include(candidate => candidate.Payments)
                .SingleOrDefaultAsync(candidate => candidate.OrderId == orderId, cancellationToken)
                ?? throw new NotFoundException($"Order {orderId} was not found.");

            var allowedNextStatus = (order.OrderStatus, request.Status) switch
            {
                (OrderStatuses.Paid, OrderStatuses.Processing) => true,
                (OrderStatuses.Processing, OrderStatuses.Shipped) => true,
                (OrderStatuses.Shipped, OrderStatuses.Delivered) => true,
                _ => false
            };
            if (!allowedNextStatus)
                throw new ConflictException(
                    $"Order status cannot transition from {order.OrderStatus} to {request.Status}.");

            order.OrderStatus = request.Status;
            await context.SaveChangesAsync(cancellationToken);
            return ToResponse(order);
        }, cancellationToken);
    }

    private async Task<Order> GetOwnedOrderAsync(
        int userId,
        int orderId,
        CancellationToken cancellationToken) =>
        await context.Orders
            .Include(order => order.OrderItems)
            .ThenInclude(item => item.Product)
            .Include(order => order.Payments)
            .SingleOrDefaultAsync(
                order => order.OrderId == orderId && order.UserId == userId,
                cancellationToken)
            ?? throw new NotFoundException($"Order {orderId} was not found.");

    private async Task<TResult> ExecuteTransactionAsync<TResult>(
        Func<Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        try
        {
            var result = await operation();
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private static OrderDetailsResponse ToResponse(Order order) =>
        new(
            order.OrderId,
            new DateTimeOffset(DateTime.SpecifyKind(order.OrderDate, DateTimeKind.Utc)),
            order.TotalAmount,
            order.OrderStatus,
            order.DeliveryAddress,
            order.OrderItems.Select(item => new OrderItemDetailsResponse(
                item.OrderItemId,
                item.ProductId,
                item.Product?.ProductName
                    ?? throw new InvalidOperationException("The order item product was not loaded."),
                item.Quantity,
                item.UnitPrice,
                item.UnitPrice * item.Quantity)).ToList(),
            order.Payments.Select(ToPaymentResponse).ToList());

    private static PaymentResponse ToPaymentResponse(Payment payment) =>
        new(
            payment.PaymentId,
            payment.OrderId,
            payment.PaymentMethod,
            payment.Amount,
            payment.PaymentStatus);
}
