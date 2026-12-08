using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;

namespace ECommerce.Api.Services;

public class CategoryService(
    IGenericRepository<Category> repository,
    IGenericRepository<Product> products) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await repository.GetAllAsync(cancellationToken))
        .Select(category => ToResponse(category))
        .ToList();

    public async Task<CategoryResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Category {id} was not found.");
        return ToResponse(category);
    }

    public async Task<CategoryResponse> CreateAsync(
        CategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        var name = request.CategoryName.Trim();
        if (await repository.ExistsAsync(
                category => category.CategoryName.ToLower() == name.ToLower(),
                cancellationToken))
        {
            throw new ConflictException($"Category '{name}' already exists.");
        }

        var category = new Category { CategoryName = name };
        await repository.AddAsync(category, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(category);
    }

    public async Task<CategoryResponse> UpdateAsync(
        int id,
        CategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        var category = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Category {id} was not found.");
        var name = request.CategoryName.Trim();
        if (await repository.ExistsAsync(
                existing => existing.CategoryId != id && existing.CategoryName.ToLower() == name.ToLower(),
                cancellationToken))
        {
            throw new ConflictException($"Category '{name}' already exists.");
        }

        category.CategoryName = name;
        repository.Update(category);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(category);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Category {id} was not found.");
        if (await products.ExistsAsync(product => product.CategoryId == id, cancellationToken))
        {
            throw new ConflictException($"Category {id} cannot be deleted while products are assigned to it.");
        }

        repository.Delete(category);
        await repository.SaveChangesAsync(cancellationToken);
    }

    private static CategoryResponse ToResponse(Category category) =>
        new(category.CategoryId, category.CategoryName);
}
