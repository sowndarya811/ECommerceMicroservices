using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;
using ProductService.Api.Entities;

namespace ProductService.Api.Repositories;

public class InventoryRepository : IInventoryRepository
{
    private readonly ProductDbContext _context;

    public InventoryRepository(ProductDbContext context)
    {
        _context = context;
    }

    public async Task<List<Inventory>> GetAllAsync()
    {
        return await _context.Inventories
            .AsNoTracking()
            .Include(i => i.Product)
            .Where(i => i.Product.IsActive)
            .OrderBy(i => i.Product.ProductName)
            .ToListAsync();
    }

    public async Task<List<Inventory>> GetLowStockAsync()
    {
        return await _context.Inventories
            .AsNoTracking()
            .Include(i => i.Product)
            .Where(i =>
                i.Product.IsActive &&
                i.AvailableStock > 0 &&
                i.AvailableStock <= i.ReorderLevel)
            .OrderBy(i => i.AvailableStock)
            .ToListAsync();
    }

    public async Task<List<Inventory>> GetOutOfStockAsync()
    {
        return await _context.Inventories
            .AsNoTracking()
            .Include(i => i.Product)
            .Where(i =>
                i.Product.IsActive &&
                i.AvailableStock == 0)
            .ToListAsync();
    }

    public async Task<Inventory?> GetByProductIdAsync(int productId)
    {
        return await _context.Inventories
            .Include(i => i.Product)
            .FirstOrDefaultAsync(i =>
                i.ProductId == productId &&
                i.Product.IsActive);
    }

    public async Task SaveAsync()
    {
        await _context.SaveChangesAsync();
    }
}