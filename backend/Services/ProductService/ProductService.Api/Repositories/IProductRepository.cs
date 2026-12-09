
using ProductService.Api.Entities;
using ProductService.Api.DTOs;

namespace ProductService.Api.Repositories;

public interface IProductRepository
{
    Task<List<Product>> GetAllAsync();

    Task<Product?> GetByIdAsync(int id);

    Task<(List<Product> Products, int TotalRecords)> SearchAsync(
        ProductSearchDto search);

    Task<bool> CategoryExistsAsync(int categoryId);

    Task<bool> ExistsByNameAsync(
        string name, int categoryId, int? excludeId = null);

    Task AddAsync(Product product);

    Task SaveAsync();
}
