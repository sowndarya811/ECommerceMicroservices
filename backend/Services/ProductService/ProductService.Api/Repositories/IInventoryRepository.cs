using ProductService.Api.Entities;

namespace ProductService.Api.Repositories;

public interface IInventoryRepository
{
    Task<List<Inventory>> GetAllAsync();

    Task<List<Inventory>> GetLowStockAsync();

    Task<List<Inventory>> GetOutOfStockAsync();

    Task<Inventory?> GetByProductIdAsync(int productId);

    Task SaveAsync();
}