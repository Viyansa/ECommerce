using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;

namespace ECommerce.Api.Services;

public class CustomerService(IGenericRepository<Customer> repository) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerResponse>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await repository.GetAllAsync(cancellationToken))
        .Select(customer => ToResponse(customer))
        .ToList();

    public async Task<CustomerResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Customer {id} was not found.");
        return ToResponse(customer);
    }

    public async Task<CustomerResponse> CreateAsync(
        CustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        var email = request.Email.Trim();
        await EnsureEmailIsAvailableAsync(email, null, cancellationToken);

        var customer = new Customer { CustomerName = request.CustomerName.Trim(), Email = email };
        await repository.AddAsync(customer, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(customer);
    }

    public async Task<CustomerResponse> UpdateAsync(
        int id,
        CustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        var customer = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Customer {id} was not found.");
        var email = request.Email.Trim();
        await EnsureEmailIsAvailableAsync(email, id, cancellationToken);

        customer.CustomerName = request.CustomerName.Trim();
        customer.Email = email;
        repository.Update(customer);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(customer);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var customer = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Customer {id} was not found.");
        repository.Delete(customer);
        await repository.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureEmailIsAvailableAsync(
        string email,
        int? currentCustomerId,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = email.ToLower();
        if (await repository.ExistsAsync(
                customer => customer.CustomerId != currentCustomerId
                    && customer.Email.ToLower() == normalizedEmail,
                cancellationToken))
        {
            throw new ConflictException($"Email '{email}' is already in use.");
        }
    }

    private static CustomerResponse ToResponse(Customer customer) =>
        new(customer.CustomerId, customer.CustomerName, customer.Email);
}
