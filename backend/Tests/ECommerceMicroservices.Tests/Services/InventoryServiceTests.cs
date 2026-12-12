using Moq;
using ProductService.Api.Entities;
using ProductService.Api.Repositories;
using ProductService.Api.Services;

namespace ECommerceMicroservices.Tests.Services;

public class InventoryServiceTests
{
    private readonly Mock<IInventoryRepository> _repository = new();

    private InventoryService CreateService()
        => new(_repository.Object);

    private static Inventory CreateInventory(int stock = 10)
    {
        var product = new Product
        {
            ProductId = 1,
            ProductName = "Laptop",
            StockQuantity = stock
        };

        return new Inventory
        {
            InventoryId = 1,
            ProductId = 1,
            AvailableStock = stock,
            ReorderLevel = 5,
            LastUpdated = DateTime.UtcNow,
            Product = product
        };
    }

    [Fact]
    public async Task AdjustStockAsync_IncreaseStock_ReturnsSuccess()
    {
        var inventory = CreateInventory();

        _repository.Setup(r => r.GetByProductIdAsync(1))
            .ReturnsAsync(inventory);

        var result = await CreateService()
            .AdjustStockAsync(1, 5, "Increase");

        Assert.True(result.Success);
        Assert.Equal(15, inventory.AvailableStock);
        Assert.Equal(15, inventory.Product.StockQuantity);

        _repository.Verify(r => r.SaveAsync(), Times.Once);
    }

    [Fact]
    public async Task AdjustStockAsync_DecreaseStock_ReturnsSuccess()
    {
        var inventory = CreateInventory();

        _repository.Setup(r => r.GetByProductIdAsync(1))
            .ReturnsAsync(inventory);

        var result = await CreateService()
            .AdjustStockAsync(1, 4, "Decrease");

        Assert.True(result.Success);
        Assert.Equal(6, inventory.AvailableStock);
        Assert.Equal(6, inventory.Product.StockQuantity);

        _repository.Verify(r => r.SaveAsync(), Times.Once);
    }

    [Fact]
    public async Task AdjustStockAsync_NegativeQuantity_ReturnsFailure()
    {
        var result = await CreateService()
            .AdjustStockAsync(1, -5, "Increase");

        Assert.False(result.Success);
        Assert.Equal("Quantity must be greater than zero.", result.Message);

        _repository.Verify(r => r.SaveAsync(), Times.Never);
    }

    [Fact]
    public async Task AdjustStockAsync_ZeroQuantity_ReturnsFailure()
    {
        var result = await CreateService()
            .AdjustStockAsync(1, 0, "Increase");

        Assert.False(result.Success);
        Assert.Equal("Quantity must be greater than zero.", result.Message);
    }

    [Fact]
    public async Task AdjustStockAsync_InsufficientStock_ReturnsFailure()
    {
        var inventory = CreateInventory(5);

        _repository.Setup(r => r.GetByProductIdAsync(1))
            .ReturnsAsync(inventory);

        var result = await CreateService()
            .AdjustStockAsync(1, 10, "Decrease");

        Assert.False(result.Success);
        Assert.Equal("Insufficient stock available.", result.Message);

        Assert.Equal(5, inventory.AvailableStock);
        Assert.Equal(5, inventory.Product.StockQuantity);

        _repository.Verify(r => r.SaveAsync(), Times.Never);
    }

    [Fact]
    public async Task AdjustStockAsync_InvalidAdjustmentType_ReturnsFailure()
    {
        var inventory = CreateInventory();

        _repository.Setup(r => r.GetByProductIdAsync(1))
            .ReturnsAsync(inventory);

        var result = await CreateService()
            .AdjustStockAsync(1, 5, "Invalid");

        Assert.False(result.Success);
        Assert.Contains("Increase or Decrease", result.Message);

        _repository.Verify(r => r.SaveAsync(), Times.Never);
    }

    [Fact]
    public async Task AdjustStockAsync_ProductNotFound_ReturnsFailure()
    {
        _repository.Setup(r => r.GetByProductIdAsync(99))
            .ReturnsAsync((Inventory?)null);

        var result = await CreateService()
            .AdjustStockAsync(99, 5, "Increase");

        Assert.False(result.Success);
        Assert.Equal("Inventory not found.", result.Message);
    }

    [Fact]
    public async Task AdjustStockAsync_InvalidProductId_ReturnsFailure()
    {
        var result = await CreateService()
            .AdjustStockAsync(0, 5, "Increase");

        Assert.False(result.Success);
        Assert.Equal("Invalid product ID.", result.Message);
    }

    [Fact]
    public async Task AdjustStockAsync_EmptyAdjustmentType_ReturnsFailure()
    {
        var result = await CreateService()
            .AdjustStockAsync(1, 5, " ");

        Assert.False(result.Success);
        Assert.Equal("Adjustment type is required.", result.Message);
    }
}