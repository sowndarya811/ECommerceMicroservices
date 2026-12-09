
using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;
using ProductService.Api.DTOs;
using ProductService.Api.Entities;

namespace ProductService.Api.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly ProductDbContext _context;

    public ProductRepository(ProductDbContext context)
    {
        _context = context;
    }

    public async Task<List<Product>> GetAllAsync()
    {
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive)
            .ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.ProductId == id && p.IsActive);
    }

    public async Task<(List<Product> Products, int TotalRecords)> SearchAsync(
        ProductSearchDto search)
    {
        var query = _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search.Keyword))
        {
            var keyword = search.Keyword.Trim();

            query = query.Where(p =>
                p.ProductName.Contains(keyword) ||
                (p.Description != null &&
                 p.Description.Contains(keyword)));
        }

        if (search.CategoryId.HasValue)
        {
            query = query.Where(p =>
                p.CategoryId == search.CategoryId.Value);
        }

        if (search.MinPrice.HasValue)
        {
            query = query.Where(p =>
                p.Price >= search.MinPrice.Value);
        }

        if (search.MaxPrice.HasValue)
        {
            query = query.Where(p =>
                p.Price <= search.MaxPrice.Value);
        }

        var totalRecords = await query.CountAsync();

        var descending = search.SortOrder.Equals(
            "desc", StringComparison.OrdinalIgnoreCase);

        query = search.SortBy.ToLower() switch
        {
            "price" => descending
                ? query.OrderByDescending(p => p.Price)
                : query.OrderBy(p => p.Price),

            "date" => descending
                ? query.OrderByDescending(p => p.CreatedAt)
                : query.OrderBy(p => p.CreatedAt),

            _ => descending
                ? query.OrderByDescending(p => p.ProductName)
                : query.OrderBy(p => p.ProductName)
        };

        var pageNumber = Math.Max(1, search.PageNumber);
        var pageSize = Math.Clamp(search.PageSize, 1, 100);

        var products = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (products, totalRecords);
    }

    public Task<bool> CategoryExistsAsync(int categoryId)
    {
        return _context.Categories.AnyAsync(
            c => c.CategoryId == categoryId);
    }

    public Task<bool> ExistsByNameAsync(
        string name, int categoryId, int? excludeId = null)
    {
        return _context.Products.AnyAsync(p =>
            p.ProductName.ToLower() == name.ToLower() &&
            p.CategoryId == categoryId &&
            p.IsActive &&
            (!excludeId.HasValue || p.ProductId != excludeId.Value));
    }

    public async Task AddAsync(Product product)
    {
        _context.Products.Add(product);
        await _context.SaveChangesAsync();
    }

    public async Task SaveAsync()
    {
        await _context.SaveChangesAsync();
    }
}
