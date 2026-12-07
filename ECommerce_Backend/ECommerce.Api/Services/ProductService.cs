using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;

namespace ECommerce.Api.Services;

public class ProductService(
    IGenericRepository<Product> products,
    IGenericRepository<Category> categories) : IProductService
{
    public async Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await products.GetAllAsync(cancellationToken))
        .Select(product => ToResponse(product))
        .ToList();

    public async Task<ProductResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product {id} was not found.");
        return ToResponse(product);
    }

    public async Task<ProductResponse> CreateAsync(
        ProductRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);

        var product = new Product();
        ApplyRequest(product, request);
        await products.AddAsync(product, cancellationToken);
        await products.SaveChangesAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task<ProductResponse> UpdateAsync(
        int id,
        ProductRequest request,
        CancellationToken cancellationToken = default)
    {
        RequestValidator.Validate(request);
        var product = await products.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product {id} was not found.");
        await EnsureCategoryExistsAsync(request.CategoryId, cancellationToken);

        ApplyRequest(product, request);
        products.Update(product);
        await products.SaveChangesAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product {id} was not found.");
        products.Delete(product);
        await products.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureCategoryExistsAsync(int categoryId, CancellationToken cancellationToken)
    {
        if (!await categories.ExistsAsync(category => category.CategoryId == categoryId, cancellationToken))
        {
            throw new NotFoundException($"Category {categoryId} was not found.");
        }
    }

    private static void ApplyRequest(Product product, ProductRequest request)
    {
        product.ProductName = request.ProductName.Trim();
        product.Price = request.Price;
        product.Stock = request.Stock;
        product.CategoryId = request.CategoryId;
    }

    private static ProductResponse ToResponse(Product product) =>
        new(product.ProductId, product.ProductName, product.Price, product.Stock, product.CategoryId);
}
