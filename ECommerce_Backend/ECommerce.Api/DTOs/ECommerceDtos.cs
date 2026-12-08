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
