using ProductService.Api.Entities;

namespace ProductService.Api.Repositories;

public interface IProductRepository
{
    Task<List<Product>> GetAllAsync();
    Task<Product?> GetByIdAsync(int id);
    Task<bool> CategoryExistsAsync(int categoryId);
    Task<bool> ExistsByNameAsync(string name, int categoryId, int? excludeId = null);
    Task AddAsync(Product product);
    Task SaveAsync();
}
