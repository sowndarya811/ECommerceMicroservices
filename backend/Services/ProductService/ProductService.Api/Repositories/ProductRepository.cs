using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;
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

    public Task<bool> CategoryExistsAsync(int categoryId)
    {
        return _context.Categories.AnyAsync(c => c.CategoryId == categoryId);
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

