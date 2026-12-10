using ECommerce.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(category => category.CategoryId);
            entity.Property(category => category.CategoryName).IsRequired().HasMaxLength(100);
            entity.HasIndex(category => category.CategoryName).IsUnique();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(user => user.UserId);
            entity.Property(user => user.Name).IsRequired().HasMaxLength(150);
            entity.Property(user => user.Email).IsRequired().HasMaxLength(256);
            entity.Property(user => user.PasswordHash).IsRequired().HasMaxLength(512);
            entity.Property(user => user.Role).IsRequired().HasMaxLength(20);
            entity.Property(user => user.IsActive).IsRequired();
            entity.HasIndex(user => user.Email).IsUnique();
        });

        modelBuilder.Entity<Cart>(entity =>
        {
            entity.HasKey(cart => cart.CartId);
            entity.Property(cart => cart.CreatedAt).IsRequired();
            entity.Property(cart => cart.UpdatedAt).IsRequired();
            entity.HasOne(cart => cart.User)
                .WithOne(user => user.Cart)
                .HasForeignKey<Cart>(cart => cart.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.ToTable("CartItems", table =>
            {
                table.HasCheckConstraint("CK_CartItems_Quantity_Positive", "[Quantity] > 0");
                table.HasCheckConstraint("CK_CartItems_UnitPrice_NonNegative", "[UnitPrice] >= 0");
            });
            entity.HasKey(cartItem => cartItem.CartItemId);
            entity.Property(cartItem => cartItem.UnitPrice).HasPrecision(18, 2);
            entity.HasIndex(cartItem => new { cartItem.CartId, cartItem.ProductId }).IsUnique();
            entity.HasOne(cartItem => cartItem.Cart)
                .WithMany(cart => cart.Items)
                .HasForeignKey(cartItem => cartItem.CartId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(cartItem => cartItem.Product)
                .WithMany(product => product.CartItems)
                .HasForeignKey(cartItem => cartItem.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products", table =>
            {
                table.HasCheckConstraint("CK_Products_Price_NonNegative", "[Price] >= 0");
                table.HasCheckConstraint("CK_Products_Stock_NonNegative", "[Stock] >= 0");
            });
            entity.HasKey(product => product.ProductId);
            entity.Property(product => product.ProductName).IsRequired().HasMaxLength(200);
            entity.Property(product => product.Price).HasPrecision(18, 2);
            entity.HasOne(product => product.Category)
                .WithMany(category => category.Products)
                .HasForeignKey(product => product.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(customer => customer.CustomerId);
            entity.Property(customer => customer.CustomerName).IsRequired().HasMaxLength(150);
            entity.Property(customer => customer.Email).IsRequired().HasMaxLength(256);
            entity.HasIndex(customer => customer.Email).IsUnique();
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders", table =>
            {
                table.HasCheckConstraint("CK_Orders_TotalAmount_NonNegative", "[TotalAmount] >= 0");
                table.HasCheckConstraint(
                    "CK_Orders_OrderStatus_Allowed",
                    "[OrderStatus] IN ('Pending', 'Paid', 'PaymentFailed', 'Processing', 'Shipped', 'Delivered', 'Cancelled')");
            });
            entity.HasKey(order => order.OrderId);
            entity.Property(order => order.OrderDate).IsRequired();
            entity.Property(order => order.TotalAmount).HasPrecision(18, 2);
            entity.Property(order => order.OrderStatus)
                .IsRequired()
                .HasMaxLength(30)
                .HasDefaultValue(OrderStatuses.Pending);
            entity.Property(order => order.DeliveryAddress).IsRequired().HasMaxLength(500);
            entity.HasOne(order => order.Customer)
                .WithMany(customer => customer.Orders)
                .HasForeignKey(order => order.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(order => order.User)
                .WithMany()
                .HasForeignKey(order => order.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems", table =>
            {
                table.HasCheckConstraint("CK_OrderItems_Quantity_Positive", "[Quantity] > 0");
                table.HasCheckConstraint("CK_OrderItems_UnitPrice_NonNegative", "[UnitPrice] >= 0");
            });
            entity.HasKey(orderItem => orderItem.OrderItemId);
            entity.Property(orderItem => orderItem.UnitPrice).HasPrecision(18, 2);
            entity.HasOne(orderItem => orderItem.Order)
                .WithMany(order => order.OrderItems)
                .HasForeignKey(orderItem => orderItem.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(orderItem => orderItem.Product)
                .WithMany(product => product.OrderItems)
                .HasForeignKey(orderItem => orderItem.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments", table =>
            {
                table.HasCheckConstraint("CK_Payments_Amount_Positive", "[Amount] > 0");
                table.HasCheckConstraint(
                    "CK_Payments_PaymentMethod_Allowed",
                    "[PaymentMethod] IN ('Card', 'UPI', 'BankTransfer', 'CashOnDelivery')");
                table.HasCheckConstraint(
                    "CK_Payments_PaymentStatus_Allowed",
                    "[PaymentStatus] IN ('Pending', 'Succeeded', 'Failed', 'Refunded')");
            });
            entity.HasKey(payment => payment.PaymentId);
            entity.Property(payment => payment.PaymentMethod).IsRequired().HasMaxLength(30);
            entity.Property(payment => payment.PaymentStatus).IsRequired().HasMaxLength(20);
            entity.Property(payment => payment.Amount).HasPrecision(18, 2);
            entity.HasOne(payment => payment.Order)
                .WithMany(order => order.Payments)
                .HasForeignKey(payment => payment.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
