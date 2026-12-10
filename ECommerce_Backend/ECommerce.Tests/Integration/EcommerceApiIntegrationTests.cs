using System.Net;
using System.Net.Http.Json;
using ECommerce.Api.Data;
using ECommerce.Api.DTOs;
using ECommerce.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using ECommerce.Api.Models;
using System.Net.Http.Headers;

namespace ECommerce.Tests.Integration;

public class EcommerceApiIntegrationTests : IAsyncLifetime
{
    private TestDatabaseFactory _database = null!;
    private TestApiApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _database = await TestDatabaseFactory.CreateAsync();
        _factory = new TestApiApplicationFactory(_database.Connection);
        _client = _factory.CreateClient();

        await using var scope = _factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();
        var passwordHasher = new PasswordHasher<User>();
        var admin = new User
        {
            Name = "Integration Admin",
            Email = "integration-admin@ecommerce.local",
            Role = "Admin",
            IsActive = true
        };
        admin.PasswordHash = passwordHasher.HashPassword(admin, "Admin@123");
        context.Users.Add(admin);
        await context.SaveChangesAsync();

        var login = await _client.PostAsJsonAsync("/api/Auth/login", new LoginRequest
        {
            Email = admin.Email,
            Password = "Admin@123"
        });
        login.EnsureSuccessStatusCode();
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth!.Token);
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _database.DisposeAsync();
    }

    [Fact]
    public async Task ApiStartsAndSwaggerListsControllers()
    {
        var response = await _client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var swagger = await response.Content.ReadAsStringAsync();
        Assert.Contains("/api/Categories", swagger);
        Assert.Contains("/api/Products", swagger);
        Assert.Contains("/api/Customers", swagger);
        Assert.Contains("/api/Orders", swagger);
        Assert.Contains("/api/Orders/checkout", swagger);
        Assert.Contains("/api/Orders/history", swagger);
        Assert.Contains("/api/Orders/history/{id}/payments", swagger);
        Assert.Contains("/api/Orders/history/{id}/cancel", swagger);
        Assert.Contains("/api/Orders/{id}/status", swagger);
        Assert.Contains("/api/OrderItems", swagger);
        Assert.Contains("/api/Products/search", swagger);
        Assert.Contains("/api/Cart", swagger);
    }

    [Fact]
    public async Task CustomerCanRegisterAuthenticateAndManageOnlyTheirOwnCart()
    {
        int productId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var category = new Category { CategoryName = "Cart Integration" };
            context.Categories.Add(category);
            await context.SaveChangesAsync();
            var product = new Product
            {
                ProductName = "Cart Test Lamp",
                Price = 12.50m,
                Stock = 5,
                CategoryId = category.CategoryId
            };
            context.Products.Add(product);
            await context.SaveChangesAsync();
            productId = product.ProductId;
        }

        var register = new RegisterRequest
        {
            Name = "Cart Customer",
            Email = "cart-customer@ecommerce.local",
            Password = "Customer@123"
        };
        var registration = await _client.PostAsJsonAsync("/api/Auth/register", register);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        var login = await _client.PostAsJsonAsync("/api/Auth/login", new LoginRequest
        {
            Email = register.Email,
            Password = register.Password
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth!.Token);

        var added = await _client.PostAsJsonAsync(
            $"/api/Cart/items/{productId}",
            new CartItemRequest { Quantity = 2 });
        Assert.Equal(HttpStatusCode.OK, added.StatusCode);
        var cart = await added.Content.ReadFromJsonAsync<CartResponse>();
        var item = Assert.Single(cart!.Items);
        Assert.Equal(25m, item.Subtotal);
        Assert.Equal(25m, cart.Total);

        var incremented = await _client.PostAsJsonAsync(
            $"/api/Cart/items/{productId}",
            new CartItemRequest { Quantity = 1 });
        Assert.Equal(HttpStatusCode.OK, incremented.StatusCode);
        cart = await incremented.Content.ReadFromJsonAsync<CartResponse>();
        item = Assert.Single(cart!.Items);
        Assert.Equal(3, item.Quantity);

        var quantityUpdate = await _client.PutAsJsonAsync(
            $"/api/Cart/items/{item.CartItemId}",
            new CartItemRequest { Quantity = 4 });
        Assert.Equal(HttpStatusCode.OK, quantityUpdate.StatusCode);
        cart = await quantityUpdate.Content.ReadFromJsonAsync<CartResponse>();
        item = Assert.Single(cart!.Items);
        Assert.Equal(50m, cart.Total);

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync(
            $"/api/Cart/items/{productId}",
            new CartItemRequest { Quantity = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync(
            $"/api/Cart/items/{item.CartItemId}",
            new CartItemRequest { Quantity = 0 })).StatusCode);

        var otherRegistration = await _client.PostAsJsonAsync("/api/Auth/register", new RegisterRequest
        {
            Name = "Other Cart Customer",
            Email = "other-cart-customer@ecommerce.local",
            Password = "Customer@123"
        });
        Assert.Equal(HttpStatusCode.Created, otherRegistration.StatusCode);
        var otherLogin = await _client.PostAsJsonAsync("/api/Auth/login", new LoginRequest
        {
            Email = "other-cart-customer@ecommerce.local",
            Password = "Customer@123"
        });
        var otherAuth = await otherLogin.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", otherAuth!.Token);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/Cart")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.PutAsJsonAsync($"/api/Cart/items/{item.CartItemId}",
                new CartItemRequest { Quantity = 1 })).StatusCode);

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth.Token);
        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/Cart/items/{item.CartItemId}")).StatusCode);
        var emptyCart = await _client.GetFromJsonAsync<CartResponse>("/api/Cart");
        Assert.Empty(emptyCart!.Items);
    }

    [Fact]
    public async Task CustomerCanCheckoutPayAndCancelOnlyTheirOwnOrder()
    {
        int productId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var category = new Category { CategoryName = "Order workflow integration" };
            context.Categories.Add(category);
            await context.SaveChangesAsync();
            var product = new Product
            {
                ProductName = "Order workflow product",
                Price = 8.25m,
                Stock = 4,
                CategoryId = category.CategoryId
            };
            context.Products.Add(product);
            await context.SaveChangesAsync();
            productId = product.ProductId;
        }

        var customer = new RegisterRequest
        {
            Name = "Checkout Customer",
            Email = "checkout-customer@ecommerce.local",
            Password = "Customer@123"
        };
        (await _client.PostAsJsonAsync("/api/Auth/register", customer)).EnsureSuccessStatusCode();
        var login = await _client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest { Email = customer.Email, Password = customer.Password });
        var auth = (await login.Content.ReadFromJsonAsync<AuthResponse>())!;
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync(
            "/api/Orders/checkout",
            new CheckoutRequest { DeliveryAddress = "18 Checkout Road" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.PostAsJsonAsync("/api/Cart/items/999999", new CartItemRequest { Quantity = 1 }))
            .StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync(
            $"/api/Cart/items/{productId}",
            new CartItemRequest { Quantity = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync(
            $"/api/Cart/items/{productId}",
            new CartItemRequest { Quantity = 2 })).StatusCode);
        var checkout = await _client.PostAsJsonAsync(
            "/api/Orders/checkout",
            new CheckoutRequest { DeliveryAddress = "18 Checkout Road" });
        Assert.Equal(HttpStatusCode.Created, checkout.StatusCode);
        Assert.NotNull(checkout.Headers.Location);
        var order = (await checkout.Content.ReadFromJsonAsync<OrderDetailsResponse>())!;
        Assert.Equal(16.50m, order.TotalAmount);
        Assert.Equal(8.25m, Assert.Single(order.Items).UnitPrice);
        Assert.Equal("Order workflow product", Assert.Single(order.Items).ProductName);

        Assert.Equal(HttpStatusCode.OK,
            (await _client.GetAsync($"/api/Orders/history/{order.OrderId}")).StatusCode);
        var history = await _client.GetFromJsonAsync<List<OrderDetailsResponse>>("/api/Orders/history");
        Assert.Equal(order.OrderId, Assert.Single(history!).OrderId);
        Assert.Equal(HttpStatusCode.OK, (await _client.PostAsJsonAsync(
            $"/api/Orders/history/{order.OrderId}/payments",
            new PaymentRequest { PaymentMethod = "Card", Amount = 16.50m })).StatusCode);

        var otherCustomer = new RegisterRequest
        {
            Name = "Other Checkout Customer",
            Email = "other-checkout-customer@ecommerce.local",
            Password = "Customer@123"
        };
        (await _client.PostAsJsonAsync("/api/Auth/register", otherCustomer)).EnsureSuccessStatusCode();
        var otherLogin = await _client.PostAsJsonAsync(
            "/api/Auth/login",
            new LoginRequest { Email = otherCustomer.Email, Password = otherCustomer.Password });
        var otherAuth = (await otherLogin.Content.ReadFromJsonAsync<AuthResponse>())!;
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", otherAuth.Token);

        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.GetAsync($"/api/Orders/history/{order.OrderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PostAsJsonAsync(
            $"/api/Orders/history/{order.OrderId}/payments",
            new PaymentRequest { PaymentMethod = "Card", Amount = 16.50m })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.PostAsync($"/api/Orders/history/{order.OrderId}/cancel", null)).StatusCode);
    }

    [Fact]
    public async Task ProductSearchEndpointReturnsPagedFilteredResultsAndValidatesPagination()
    {
        var category = await CreateAsync<CategoryResponse>(
            "/api/Categories",
            new CategoryRequest { CategoryName = "Search Integration" });
        var categoryId = Assert.IsType<CategoryResponse>(category.Value).CategoryId;
        await CreateAsync<ProductResponse>("/api/Products", new ProductRequest
        {
            ProductName = "Search Lamp A",
            Price = 20m,
            Stock = 5,
            CategoryId = categoryId
        });
        await CreateAsync<ProductResponse>("/api/Products", new ProductRequest
        {
            ProductName = "Search Lamp B",
            Price = 30m,
            Stock = 5,
            CategoryId = categoryId
        });

        var search = await _client.GetFromJsonAsync<ProductSearchResponse>(
            $"/api/Products/search?Keyword=lamp&CategoryId={categoryId}&MinPrice=20&MaxPrice=30" +
            "&SortBy=price&SortOrder=desc&PageNumber=1&PageSize=1");

        Assert.Equal(2, search!.TotalCount);
        Assert.Equal(2, search.TotalPages);
        Assert.Equal("Search Lamp B", Assert.Single(search.Products).ProductName);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _client.GetAsync("/api/Products/search?PageNumber=0")).StatusCode);
    }

    [Fact]
    public async Task CrudEndpointsWorkTogetherAgainstSqlite()
    {
        var category = await CreateAsync<CategoryResponse>(
            "/api/Categories",
            new CategoryRequest { CategoryName = "Books" });
        Assert.Equal(HttpStatusCode.Created, category.StatusCode);
        var categoryValue = Assert.IsType<CategoryResponse>(category.Value);

        var categoryList = await _client.GetFromJsonAsync<List<CategoryResponse>>("/api/Categories");
        Assert.Contains(categoryList!, item => item.CategoryId == categoryValue.CategoryId);
        Assert.Equal(
            categoryValue.CategoryId,
            (await _client.GetFromJsonAsync<CategoryResponse>($"/api/Categories/{categoryValue.CategoryId}"))!
            .CategoryId);

        var updatedCategory = await _client.PutAsJsonAsync(
            $"/api/Categories/{categoryValue.CategoryId}",
            new CategoryRequest { CategoryName = "Updated Books" });
        Assert.Equal(HttpStatusCode.OK, updatedCategory.StatusCode);

        var duplicateCategory = await _client.PostAsJsonAsync(
            "/api/Categories",
            new CategoryRequest { CategoryName = "Updated Books" });
        Assert.Equal(HttpStatusCode.Conflict, duplicateCategory.StatusCode);

        var customerResult = await CreateAsync<CustomerResponse>(
            "/api/Customers",
            new CustomerRequest { CustomerName = "Casey", Email = "casey@example.com" });
        Assert.Equal(HttpStatusCode.Created, customerResult.StatusCode);
        var customer = Assert.IsType<CustomerResponse>(customerResult.Value);
        Assert.Contains(
            (await _client.GetFromJsonAsync<List<CustomerResponse>>("/api/Customers"))!,
            item => item.CustomerId == customer.CustomerId);
        Assert.Equal(customer.CustomerId,
            (await _client.GetFromJsonAsync<CustomerResponse>($"/api/Customers/{customer.CustomerId}"))!.CustomerId);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync(
            $"/api/Customers/{customer.CustomerId}",
            new CustomerRequest { CustomerName = "Casey Updated", Email = "casey@example.com" })).StatusCode);

        var productResult = await CreateAsync<ProductResponse>(
            "/api/Products",
            new ProductRequest
            {
                ProductName = "Novel",
                Price = 12.50m,
                Stock = 10,
                CategoryId = categoryValue.CategoryId
            });
        Assert.Equal(HttpStatusCode.Created, productResult.StatusCode);
        var product = Assert.IsType<ProductResponse>(productResult.Value);
        Assert.Equal(HttpStatusCode.Conflict,
            (await _client.DeleteAsync($"/api/Categories/{categoryValue.CategoryId}")).StatusCode);
        Assert.Contains(
            (await _client.GetFromJsonAsync<List<ProductResponse>>("/api/Products"))!,
            item => item.ProductId == product.ProductId);
        Assert.Equal(product.ProductId,
            (await _client.GetFromJsonAsync<ProductResponse>($"/api/Products/{product.ProductId}"))!.ProductId);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync(
            $"/api/Products/{product.ProductId}",
            new ProductRequest
            {
                ProductName = "Updated Novel",
                Price = 15m,
                Stock = 8,
                CategoryId = categoryValue.CategoryId
            })).StatusCode);

        var orderResult = await CreateAsync<OrderResponse>(
            "/api/Orders",
            new OrderRequest { OrderDate = DateTime.UtcNow, CustomerId = customer.CustomerId });
        Assert.Equal(HttpStatusCode.Created, orderResult.StatusCode);
        var order = Assert.IsType<OrderResponse>(orderResult.Value);
        Assert.Contains(
            (await _client.GetFromJsonAsync<List<OrderResponse>>("/api/Orders"))!,
            item => item.OrderId == order.OrderId);
        Assert.Equal(order.OrderId,
            (await _client.GetFromJsonAsync<OrderResponse>($"/api/Orders/{order.OrderId}"))!.OrderId);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync(
            $"/api/Orders/{order.OrderId}",
            new OrderRequest { OrderDate = DateTime.UtcNow.AddMinutes(1), CustomerId = customer.CustomerId }))
            .StatusCode);

        var orderItemResult = await CreateAsync<OrderItemResponse>(
            "/api/OrderItems",
            new OrderItemRequest
            {
                Quantity = 2,
                UnitPrice = 15m,
                OrderId = order.OrderId,
                ProductId = product.ProductId
            });
        Assert.Equal(HttpStatusCode.Created, orderItemResult.StatusCode);
        var orderItem = Assert.IsType<OrderItemResponse>(orderItemResult.Value);
        Assert.Contains(
            (await _client.GetFromJsonAsync<List<OrderItemResponse>>("/api/OrderItems"))!,
            item => item.OrderItemId == orderItem.OrderItemId);
        Assert.Equal(orderItem.OrderItemId,
            (await _client.GetFromJsonAsync<OrderItemResponse>(
                $"/api/OrderItems/{orderItem.OrderItemId}"))!.OrderItemId);
        Assert.Equal(HttpStatusCode.OK, (await _client.PutAsJsonAsync(
            $"/api/OrderItems/{orderItem.OrderItemId}",
            new OrderItemRequest
            {
                Quantity = 3,
                UnitPrice = 15m,
                OrderId = order.OrderId,
                ProductId = product.ProductId
            })).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/OrderItems/{orderItem.OrderItemId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/Orders/{order.OrderId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/Products/{product.ProductId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/Customers/{customer.CustomerId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/Categories/{categoryValue.CategoryId}")).StatusCode);
    }

    [Fact]
    public async Task InvalidAndMissingRequestsReturnExpectedErrors()
    {
        var invalidProduct = await _client.PostAsJsonAsync("/api/Products", new ProductRequest
        {
            ProductName = "",
            Price = 0,
            Stock = -1,
            CategoryId = 0
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidProduct.StatusCode);

        var invalidEmail = await _client.PostAsJsonAsync("/api/Customers", new CustomerRequest
        {
            CustomerName = "Casey",
            Email = "not-an-email"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidEmail.StatusCode);

        var missingCategory = await _client.GetAsync("/api/Categories/999999");
        Assert.Equal(HttpStatusCode.NotFound, missingCategory.StatusCode);
    }

    [Fact]
    public async Task RoleAuthorizationDistinguishesAdminAndCustomer()
    {
        var registration = await _client.PostAsJsonAsync("/api/Auth/register", new RegisterRequest
        {
            Name = "Integration Customer",
            Email = "integration-customer@ecommerce.local",
            Password = "Customer@123"
        });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var customer = await registration.Content.ReadFromJsonAsync<AuthResponse>();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", customer!.Token);
        var customerCreate = await _client.PostAsJsonAsync(
            "/api/Categories",
            new CategoryRequest { CategoryName = "Forbidden Category" });
        Assert.Equal(HttpStatusCode.Forbidden, customerCreate.StatusCode);

        _client.DefaultRequestHeaders.Authorization = null;
        var unauthenticatedCreate = await _client.PostAsJsonAsync(
            "/api/Categories",
            new CategoryRequest { CategoryName = "Unauthorized Category" });
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticatedCreate.StatusCode);

        var publicCategories = await _client.GetAsync("/api/Categories");
        Assert.Equal(HttpStatusCode.OK, publicCategories.StatusCode);
    }

    private async Task<(HttpStatusCode StatusCode, object? Value)> CreateAsync<T>(
        string route,
        object request)
    {
        var response = await _client.PostAsJsonAsync(route, request);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"POST {route} returned {(int)response.StatusCode} {response.StatusCode}: {body}");
        }
        var result = await response.Content.ReadFromJsonAsync<T>();
        return (response.StatusCode, result);
    }
}
