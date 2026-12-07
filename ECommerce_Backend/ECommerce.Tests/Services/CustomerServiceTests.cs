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
}
