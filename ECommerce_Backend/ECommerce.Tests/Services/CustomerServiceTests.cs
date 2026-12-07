using System.Linq.Expressions;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;
using ECommerce.Api.Services;
using Moq;

namespace ECommerce.Tests.Services;

public class CustomerServiceTests
{
    private readonly Mock<IGenericRepository<Customer>> _repository = new();
    private readonly CustomerService _service;

    public CustomerServiceTests() => _service = new CustomerService(_repository.Object);

    [Fact]
    public async Task CreateAsync_RejectsDuplicateEmailIgnoringCase()
    {
        _repository.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Customer, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(new CustomerRequest
        {
            CustomerName = "A Customer",
            Email = "person@example.com"
        }));
    }

    [Fact]
    public async Task CreateAsync_RejectsInvalidEmail()
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() => _service.CreateAsync(new CustomerRequest
        {
            CustomerName = "A Customer",
            Email = "not-an-email"
        }));

        _repository.Verify(repository => repository.AddAsync(
            It.IsAny<Customer>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCustomerResponse()
    {
        _repository.Setup(repository => repository.GetByIdAsync(4, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Customer
            {
                CustomerId = 4,
                CustomerName = "A Customer",
                Email = "person@example.com"
            });

        var result = await _service.GetByIdAsync(4);

        Assert.Equal(4, result.CustomerId);
        Assert.Equal("person@example.com", result.Email);
    }

    [Fact]
    public async Task CreateAsync_AddsCustomerAndTrimsFields()
    {
        _repository.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Customer, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repository.Setup(repository => repository.AddAsync(It.IsAny<Customer>(), It.IsAny<CancellationToken>()))
            .Callback<Customer, CancellationToken>((customer, _) => customer.CustomerId = 5)
            .Returns(Task.CompletedTask);

        var result = await _service.CreateAsync(new CustomerRequest
        {
            CustomerName = "  Casey Customer  ",
            Email = "  casey@example.com  "
        });

        Assert.Equal(new CustomerResponse(5, "Casey Customer", "casey@example.com"), result);
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMappedCustomers()
    {
        _repository.Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Customer>
            {
                new() { CustomerId = 5, CustomerName = "Casey", Email = "casey@example.com" }
            });

        var result = await _service.GetAllAsync();

        Assert.Equal(new CustomerResponse(5, "Casey", "casey@example.com"), Assert.Single(result));
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingCustomer()
    {
        var customer = new Customer { CustomerId = 5, CustomerName = "Old", Email = "old@example.com" };
        _repository.Setup(repository => repository.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);
        _repository.Setup(repository => repository.ExistsAsync(
                It.IsAny<Expression<Func<Customer, bool>>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _service.UpdateAsync(5, new CustomerRequest
        {
            CustomerName = "New",
            Email = "new@example.com"
        });

        Assert.Equal(new CustomerResponse(5, "New", "new@example.com"), result);
        _repository.Verify(repository => repository.Update(customer), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ThrowsWhenCustomerDoesNotExist()
    {
        _repository.Setup(repository => repository.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Customer?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(5, new CustomerRequest
        {
            CustomerName = "New",
            Email = "new@example.com"
        }));
    }

    [Fact]
    public async Task DeleteAsync_DeletesExistingCustomer()
    {
        var customer = new Customer { CustomerId = 5, CustomerName = "Casey", Email = "casey@example.com" };
        _repository.Setup(repository => repository.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        await _service.DeleteAsync(5);

        _repository.Verify(repository => repository.Delete(customer), Times.Once);
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ThrowsWhenCustomerDoesNotExist()
    {
        _repository.Setup(repository => repository.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Customer?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(5));
    }
}
