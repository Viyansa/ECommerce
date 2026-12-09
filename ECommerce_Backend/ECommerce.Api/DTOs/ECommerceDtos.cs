using System.ComponentModel.DataAnnotations;

namespace ECommerce.Api.DTOs;

public sealed class RegisterRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "Password must contain an uppercase letter, lowercase letter, and number.")]
    public string Password { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public sealed record AuthResponse(
    string Token,
    int UserId,
    string Name,
    string Email,
    string Role,
    DateTimeOffset ExpiresAt);

public class CategoryRequest
{
    [Required, StringLength(100)]
    public string CategoryName { get; set; } = string.Empty;
}

public record CategoryResponse(int CategoryId, string CategoryName);

public class ProductRequest
{
    [Required, StringLength(200)]
    public string ProductName { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "9999999999999999")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int Stock { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }
}

public record ProductResponse(int ProductId, string ProductName, decimal Price, int Stock, int CategoryId);

/// <summary>Filters, sorts, and paginates product search results.</summary>
public sealed record ProductSearchRequest
{
    [StringLength(200)]
    public string? Keyword { get; init; }

    [Range(1, int.MaxValue)]
    public int? CategoryId { get; init; }

    [Range(typeof(decimal), "0", "9999999999999999")]
    public decimal? MinPrice { get; init; }

    [Range(typeof(decimal), "0", "9999999999999999")]
    public decimal? MaxPrice { get; init; }

    /// <summary>Sort field: name, productName, or price.</summary>
    public string SortBy { get; init; } = "name";

    /// <summary>Sort direction: asc or desc.</summary>
    public string SortOrder { get; init; } = "asc";

    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 10;
}

/// <summary>A page of matching products and its pagination metadata.</summary>
public sealed record ProductSearchResponse(
    IReadOnlyList<ProductResponse> Products,
    int TotalCount,
    int PageNumber,
    int PageSize,
    int TotalPages);

/// <summary>Quantity requested for a product in the customer's cart.</summary>
public sealed record CartItemRequest
{
    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
}

/// <summary>A product and calculated subtotal in a customer's cart.</summary>
public sealed record CartItemResponse(
    int CartItemId,
    int ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal Subtotal);

/// <summary>The authenticated customer's cart and its calculated total.</summary>
public sealed record CartResponse(
    int CartId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<CartItemResponse> Items,
    decimal Total);

public class CustomerRequest
{
    [Required, StringLength(150)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;
}

public record CustomerResponse(int CustomerId, string CustomerName, string Email);

public class OrderRequest
{
    [Required]
    public DateTime? OrderDate { get; set; }

    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }
}

public record OrderResponse(int OrderId, DateTime OrderDate, int CustomerId);

public class OrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999")]
    public decimal UnitPrice { get; set; }

    [Range(1, int.MaxValue)]
    public int OrderId { get; set; }

    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }
}

public record OrderItemResponse(
    int OrderItemId,
    int Quantity,
    decimal UnitPrice,
    int OrderId,
    int ProductId);
