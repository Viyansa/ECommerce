using ECommerce.Api.Data;
using ECommerce.Api.Interfaces;
using ECommerce.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Repositories;

public sealed class ProductSearchRepository(ApplicationDbContext context) : IProductSearchRepository
{
    public async Task<(IReadOnlyList<Product> Products, int TotalCount)> SearchAsync(
        string? keyword,
        int? categoryId,
        decimal? minPrice,
        decimal? maxPrice,
        bool sortByPrice,
        bool descending,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.Products.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var normalizedKeyword = keyword.ToLower();
            query = query.Where(product => product.ProductName.ToLower().Contains(normalizedKeyword));
        }
        if (categoryId.HasValue)
            query = query.Where(product => product.CategoryId == categoryId.Value);
        if (minPrice.HasValue)
            query = query.Where(product => product.Price >= minPrice.Value);
        if (maxPrice.HasValue)
            query = query.Where(product => product.Price <= maxPrice.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        IOrderedQueryable<Product> orderedQuery;
        if (sortByPrice)
        {
            orderedQuery = descending
                ? query.OrderByDescending(product => product.Price)
                : query.OrderBy(product => product.Price);
        }
        else
        {
            orderedQuery = descending
                ? query.OrderByDescending(product => product.ProductName)
                : query.OrderBy(product => product.ProductName);
        }

        var page = await orderedQuery
            .ThenBy(product => product.ProductId)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (page, totalCount);
    }
}
