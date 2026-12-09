
using ProductService.Api.Entities;

namespace ProductService.Api.Repositories;

public interface ICartRepository
{
    Task<Cart?> GetCartByUserIdAsync(int userId);
    Task<Product?> GetProductByIdAsync(int productId);
    Task AddCartAsync(Cart cart);
    Task SaveAsync();
}