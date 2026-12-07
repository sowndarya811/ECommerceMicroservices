using ProductService.Api.Entities;

namespace ProductService.Api.Repositories;

public interface ICategoryRepository
{
    Task<List<Category>> GetAllAsync();
    Task<Category?> GetByIdAsync(int id);
    Task<bool> ExistsByNameAsync(string name, int? excludeId = null);
    Task AddAsync(Category category);
    Task SaveAsync();
    Task DeleteAsync(Category category);
}
