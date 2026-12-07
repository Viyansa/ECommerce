using ECommerce.Api.Controllers;
using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ECommerce.Tests.Controllers;

public class CustomersControllerTests
{
    private readonly Mock<ICustomerService> _service = new();
    private CustomersController CreateController() => new(_service.Object);

    [Fact]
    public async Task GetAll_ReturnsOkWithCustomers()
    {
        IReadOnlyList<CustomerResponse> customers = [new(1, "Casey", "casey@example.com")];
        _service.Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(customers);

        var result = await CreateController().GetAll(CancellationToken.None);

        Assert.Same(customers, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task GetById_ReturnsOkWithCustomer()
    {
        var customer = new CustomerResponse(1, "Casey", "casey@example.com");
        _service.Setup(service => service.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(customer);

        var result = await CreateController().GetById(1, CancellationToken.None);

        Assert.Same(customer, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAction()
    {
        var customer = new CustomerResponse(1, "Casey", "casey@example.com");
        _service.Setup(service => service.CreateAsync(It.IsAny<CustomerRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        var result = await CreateController().Create(new CustomerRequest(), CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(CustomersController.GetById), created.ActionName);
        Assert.Equal(1, created.RouteValues!["id"]);
        Assert.Same(customer, created.Value);
    }

    [Fact]
    public async Task Update_ReturnsOkWithUpdatedCustomer()
    {
        var customer = new CustomerResponse(1, "Casey", "casey@example.com");
        _service.Setup(service => service.UpdateAsync(
                1, It.IsAny<CustomerRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        var result = await CreateController().Update(1, new CustomerRequest(), CancellationToken.None);

        Assert.Same(customer, Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task Delete_ReturnsNoContent()
    {
        var result = await CreateController().Delete(1, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        _service.Verify(service => service.DeleteAsync(1, It.IsAny<CancellationToken>()), Times.Once);
    }
}
