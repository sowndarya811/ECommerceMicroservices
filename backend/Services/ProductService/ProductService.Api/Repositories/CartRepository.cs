
using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;
using ProductService.Api.Entities;

namespace ProductService.Api.Repositories;

public class CartRepository : ICartRepository
{
    private readonly ProductDbContext _context;

    public CartRepository(ProductDbContext context)
    {
        _context = context;
    }

    public async Task<Cart?> GetCartByUserIdAsync(int userId)
    {
        return await _context.Carts
            .Include(c => c.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p.Inventory)
            .FirstOrDefaultAsync(c => c.UserId == userId);
    }

    public async Task<Product?> GetProductByIdAsync(int productId)
    {
        return await _context.Products
            .Include(p => p.Inventory)
            .FirstOrDefaultAsync(p =>
                p.ProductId == productId && p.IsActive);
    }

    public async Task AddCartAsync(Cart cart)
    {
        await _context.Carts.AddAsync(cart);
    }

    public async Task SaveAsync()
    {
        await _context.SaveChangesAsync();
    }
}
