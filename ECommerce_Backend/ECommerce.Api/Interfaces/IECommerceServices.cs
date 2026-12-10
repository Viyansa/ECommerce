using ECommerce.Api.DTOs;

namespace ECommerce.Api.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CategoryResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CategoryResponse> CreateAsync(CategoryRequest request, CancellationToken cancellationToken = default);
    Task<CategoryResponse> UpdateAsync(int id, CategoryRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IProductService
{
    Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ProductSearchResponse> SearchAsync(
        ProductSearchRequest request,
        CancellationToken cancellationToken = default);
    Task<ProductResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ProductResponse> CreateAsync(ProductRequest request, CancellationToken cancellationToken = default);
    Task<ProductResponse> UpdateAsync(int id, ProductRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CustomerResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CustomerResponse> CreateAsync(CustomerRequest request, CancellationToken cancellationToken = default);
    Task<CustomerResponse> UpdateAsync(int id, CustomerRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IOrderService
{
    Task<IReadOnlyList<OrderResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<OrderResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<OrderResponse> CreateAsync(OrderRequest request, CancellationToken cancellationToken = default);
    Task<OrderResponse> UpdateAsync(int id, OrderRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IOrderManagementService
{
    Task<OrderDetailsResponse> CheckoutAsync(
        int userId,
        CheckoutRequest request,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderDetailsResponse>> GetHistoryAsync(
        int userId,
        CancellationToken cancellationToken = default);
    Task<OrderDetailsResponse> GetOrderAsync(
        int userId,
        int orderId,
        CancellationToken cancellationToken = default);
    Task<PaymentResponse> ProcessPaymentAsync(
        int userId,
        int orderId,
        PaymentRequest request,
        CancellationToken cancellationToken = default);
    Task<OrderDetailsResponse> CancelAsync(
        int userId,
        int orderId,
        CancellationToken cancellationToken = default);
    Task<OrderDetailsResponse> UpdateStatusAsync(
        int orderId,
        OrderStatusRequest request,
        CancellationToken cancellationToken = default);
}

public interface IOrderItemService
{
    Task<IReadOnlyList<OrderItemResponse>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<OrderItemResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<OrderItemResponse> CreateAsync(OrderItemRequest request, CancellationToken cancellationToken = default);
    Task<OrderItemResponse> UpdateAsync(int id, OrderItemRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}

public interface ICartService
{
    Task<CartResponse> AddItemAsync(
        int userId,
        int productId,
        int quantity,
        CancellationToken cancellationToken = default);
    Task<CartResponse> GetCartAsync(int userId, CancellationToken cancellationToken = default);
    Task<CartResponse> UpdateItemQuantityAsync(
        int userId,
        int cartItemId,
        int quantity,
        CancellationToken cancellationToken = default);
    Task RemoveItemAsync(int userId, int cartItemId, CancellationToken cancellationToken = default);
}
