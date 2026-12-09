using ECommerce.Api.DTOs;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;

namespace ECommerce.Api.Services;

public class ProductService(
    IGenericRepository<Product> products,
    IGenericRepository<Category> categories,
    IProductSearchRepository searchRepository) : IProductService
{
    public async Task<IReadOnlyList<ProductResponse>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await products.GetAllAsync(cancellationToken))
        .Select(product => ToResponse(product))
        .ToList();

    public async Task<ProductSearchResponse> SearchAsync(
        ProductSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.PageNumber < 1)
            throw new BusinessValidationException("Page number must be greater than zero.");
        if (request.PageSize < 1 || request.PageSize > 100)
            throw new BusinessValidationException("Page size must be between 1 and 100.");
        if ((long)(request.PageNumber - 1) * request.PageSize > int.MaxValue)
            throw new BusinessValidationException("The requested page is too large.");
        if (request.CategoryId is <= 0)
            throw new BusinessValidationException("Category ID must be greater than zero.");
        if (request.MinPrice is < 0 || request.MaxPrice is < 0)
            throw new BusinessValidationException("Price filters cannot be negative.");
        if (request.MinPrice.HasValue && request.MaxPrice.HasValue &&
            request.MinPrice.Value > request.MaxPrice.Value)
        {
            throw new BusinessValidationException("Minimum price cannot exceed maximum price.");
        }

        var sortByPrice = request.SortBy?.ToLowerInvariant() switch
        {
            "name" => false,
            "productname" => false,
            "price" => true,
            _ => throw new BusinessValidationException("Sort by must be 'name', 'productName', or 'price'.")
        };
        var descending = request.SortOrder?.ToLowerInvariant() switch
        {
            "asc" => false,
            "desc" => true,
            _ => throw new BusinessValidationException("Sort order must be 'asc' or 'desc'.")
        };

        var (matches, totalCount) = await searchRepository.SearchAsync(
            request.Keyword?.Trim(),
            request.CategoryId,
            request.MinPrice,
            request.MaxPrice,
            sortByPrice,
            descending,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return new ProductSearchResponse(
            matches.Select(ToResponse).ToList(),
            totalCount,
            request.PageNumber,
            request.PageSize,
            (int)Math.Ceiling(totalCount / (double)request.PageSize));
    }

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
