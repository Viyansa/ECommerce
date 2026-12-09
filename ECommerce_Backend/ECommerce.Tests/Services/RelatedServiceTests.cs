using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.Tests.Services;

public class RelatedServiceTests
{
    [Fact]
    public async Task ProductService_RejectsNegativePrice()
    {
        var productRepository = new Mock<IGenericRepository<Product>>();
        var categoryRepository = new Mock<IGenericRepository<Category>>();
        var searchRepository = new Mock<IProductSearchRepository>();
        var service = new ProductService(productRepository.Object, categoryRepository.Object, searchRepository.Object);

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.CreateAsync(new ProductRequest
        {
            ProductName = "Item",
            Price = -1,
            Stock = 1,
            CategoryId = 1
        }));
    }

    [Fact]
    public async Task ProductService_RejectsMissingCategory()
    {
        var productRepository = new Mock<IGenericRepository<Product>>();
        var categoryRepository = new Mock<IGenericRepository<Category>>();
        var searchRepository = new Mock<IProductSearchRepository>();
        categoryRepository.Setup(repository => repository.ExistsAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Category, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var service = new ProductService(productRepository.Object, categoryRepository.Object, searchRepository.Object);

        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(new ProductRequest
        {
            ProductName = "Item",
            Price = 10,
            Stock = 1,
            CategoryId = 1
        }));
    }

    [Fact]
    public async Task OrderService_RejectsMissingCustomer()
    {
        var orderRepository = new Mock<IGenericRepository<Order>>();
        var customerRepository = new Mock<IGenericRepository<Customer>>();
        customerRepository.Setup(repository => repository.ExistsAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Customer, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var service = new OrderService(orderRepository.Object, customerRepository.Object);

        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(new OrderRequest
        {
            OrderDate = DateTime.UtcNow,
            CustomerId = 9
        }));
    }

    [Fact]
    public async Task OrderItemService_RejectsZeroQuantity()
    {
        var orderItemRepository = new Mock<IGenericRepository<OrderItem>>();
        var orderRepository = new Mock<IGenericRepository<Order>>();
        var productRepository = new Mock<IGenericRepository<Product>>();
        var service = new OrderItemService(orderItemRepository.Object, orderRepository.Object, productRepository.Object);

        await Assert.ThrowsAsync<BusinessValidationException>(() => service.CreateAsync(new OrderItemRequest
        {
            Quantity = 0,
            UnitPrice = 10,
            OrderId = 1,
            ProductId = 1
        }));
    }

    [Fact]
    public async Task OrderItemService_RejectsMissingProduct()
    {
        var orderItemRepository = new Mock<IGenericRepository<OrderItem>>();
        var orderRepository = new Mock<IGenericRepository<Order>>();
        var productRepository = new Mock<IGenericRepository<Product>>();
        orderRepository.Setup(repository => repository.ExistsAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Order, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        productRepository.Setup(repository => repository.ExistsAsync(
                It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var service = new OrderItemService(orderItemRepository.Object, orderRepository.Object, productRepository.Object);

        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(new OrderItemRequest
        {
            Quantity = 1,
            UnitPrice = 10,
            OrderId = 1,
            ProductId = 2
        }));
    }
}
