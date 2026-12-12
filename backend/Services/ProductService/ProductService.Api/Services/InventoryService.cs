using ProductService.Api.Entities;
using ProductService.Api.Repositories;

namespace ProductService.Api.Services;

public interface IInventoryService
{
    Task<List<Inventory>> GetAllAsync();

    Task<List<Inventory>> GetLowStockAsync();

    Task<List<Inventory>> GetOutOfStockAsync();

    Task<Inventory?> GetByProductIdAsync(int productId);

    Task<(bool Success, string Message, Inventory? Inventory)>
        AdjustStockAsync(int productId, int quantity, string? adjustmentType);
}

public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _repository;

    public InventoryService(IInventoryRepository repository)
    {
        _repository = repository;
    }

    public Task<List<Inventory>> GetAllAsync()
        => _repository.GetAllAsync();

    public Task<List<Inventory>> GetLowStockAsync()
        => _repository.GetLowStockAsync();

    public Task<List<Inventory>> GetOutOfStockAsync()
        => _repository.GetOutOfStockAsync();

    public Task<Inventory?> GetByProductIdAsync(int productId)
        => _repository.GetByProductIdAsync(productId);

    public async Task<(bool Success, string Message, Inventory? Inventory)>
        AdjustStockAsync(int productId, int quantity, string? adjustmentType)
    {
        if (productId <= 0)
            return (false, "Invalid product ID.", null);

        if (quantity <= 0)
            return (false, "Quantity must be greater than zero.", null);

        if (string.IsNullOrWhiteSpace(adjustmentType))
            return (false, "Adjustment type is required.", null);

        var inventory = await _repository.GetByProductIdAsync(productId);

        if (inventory is null)
            return (false, "Inventory not found.", null);

        switch (adjustmentType.Trim().ToLowerInvariant())
        {
            case "increase":
                if (inventory.AvailableStock > int.MaxValue - quantity)
                    return (false, "Stock quantity is too large.", null);

                inventory.AvailableStock += quantity;
                break;

            case "decrease":
                if (quantity > inventory.AvailableStock)
                    return (false, "Insufficient stock available.", null);

                inventory.AvailableStock -= quantity;
                break;

            default:
                return (false, "Adjustment type must be Increase or Decrease.", null);
        }

        // Keep Product and Inventory stock synchronized.
        inventory.Product.StockQuantity = inventory.AvailableStock;

        inventory.LastUpdated = DateTime.UtcNow;

        await _repository.SaveAsync();

        return (true, "Stock adjusted successfully.", inventory);
    }
}