using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProductService.Api.Controllers;
using ProductService.Api.DTOs;
using ProductService.Api.Entities;
using ProductService.Api.Services;
using System.Reflection;

namespace ECommerceMicroservices.Tests.Controllers;

public class InventoryControllerTests
{
    private readonly Mock<IInventoryService> _service = new();

    private InventoryController CreateController()
        => new(_service.Object);

    private static Inventory CreateInventory()
    {
        var product = new Product
        {
            ProductId = 1,
            ProductName = "Laptop",
            StockQuantity = 20
        };

        return new Inventory
        {
            InventoryId = 1,
            ProductId = 1,
            AvailableStock = 20,
            ReorderLevel = 10,
            LastUpdated = DateTime.UtcNow,
            Product = product
        };
    }

    [Fact]
    public async Task GetAll_ReturnsOk()
    {
        _service.Setup(s => s.GetAllAsync())
            .ReturnsAsync(new List<Inventory> { CreateInventory() });

        var result = await CreateController().GetAll();

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Single((IEnumerable<InventoryResponseDto>)ok.Value!);
    }

    [Fact]
    public async Task GetLowStock_ReturnsOk()
    {
        _service.Setup(s => s.GetLowStockAsync())
            .ReturnsAsync(new List<Inventory>());

        var result = await CreateController().GetLowStock();

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task GetOutOfStock_ReturnsOk()
    {
        _service.Setup(s => s.GetOutOfStockAsync())
            .ReturnsAsync(new List<Inventory>());

        var result = await CreateController().GetOutOfStock();

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task GetByProductId_InvalidId_ReturnsBadRequest()
    {
        var result = await CreateController().GetByProductId(0);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task GetByProductId_MissingInventory_ReturnsNotFound()
    {
        _service.Setup(s => s.GetByProductIdAsync(99))
            .ReturnsAsync((Inventory?)null);

        var result = await CreateController().GetByProductId(99);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task AdjustStock_ValidRequest_ReturnsOk()
    {
        var inventory = CreateInventory();

        _service.Setup(s => s.AdjustStockAsync(1, 5, "Increase"))
            .ReturnsAsync((true, "Stock adjusted successfully.", inventory));

        var dto = new StockAdjustmentDto
        {
            Quantity = 5,
            AdjustmentType = "Increase"
        };

        var result = await CreateController().AdjustStock(1, dto);

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task AdjustStock_InvalidRequest_ReturnsBadRequest()
    {
        _service.Setup(s => s.AdjustStockAsync(1, -5, "Increase"))
            .ReturnsAsync((false, "Quantity must be greater than zero.", (Inventory?)null));

        var dto = new StockAdjustmentDto
        {
            Quantity = -5,
            AdjustmentType = "Increase"
        };

        var result = await CreateController().AdjustStock(1, dto);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void InventoryController_RequiresAdminRole()
    {
        var attribute = typeof(InventoryController)
            .GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal("Admin", attribute.Roles);
    }
}