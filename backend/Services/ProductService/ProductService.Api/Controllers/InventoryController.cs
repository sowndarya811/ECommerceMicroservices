using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.Api.DTOs;
using ProductService.Api.Services;

namespace ProductService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _service;

    public InventoryController(IInventoryService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var inventory = await _service.GetAllAsync();
        return Ok(inventory.Select(ToDto));
    }

    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStock()
    {
        var inventory = await _service.GetLowStockAsync();
        return Ok(inventory.Select(ToDto));
    }

    [HttpGet("out-of-stock")]
    public async Task<IActionResult> GetOutOfStock()
    {
        var inventory = await _service.GetOutOfStockAsync();
        return Ok(inventory.Select(ToDto));
    }

    [HttpGet("{productId:int}")]
    public async Task<IActionResult> GetByProductId(int productId)
    {
        if (productId <= 0)
            return BadRequest(new { message = "Invalid product ID." });

        var inventory = await _service.GetByProductIdAsync(productId);

        if (inventory is null)
            return NotFound(new { message = "Inventory not found." });

        return Ok(ToDto(inventory));
    }

    [HttpPut("{productId:int}/adjust")]
    public async Task<IActionResult> AdjustStock(
        int productId,
        StockAdjustmentDto dto)
    {
        var result = await _service.AdjustStockAsync(
            productId,
            dto.Quantity,
            dto.AdjustmentType);

        if (!result.Success)
        {
            if (result.Message == "Inventory not found.")
                return NotFound(new { message = result.Message });

            return BadRequest(new { message = result.Message });
        }

        return Ok(new
        {
            message = result.Message,
            inventory = ToDto(result.Inventory!)
        });
    }

    private static InventoryResponseDto ToDto(
        ProductService.Api.Entities.Inventory inventory)
    {
        return new InventoryResponseDto
        {
            InventoryId = inventory.InventoryId,
            ProductId = inventory.ProductId,
            ProductName = inventory.Product.ProductName,
            AvailableStock = inventory.AvailableStock,
            ReorderLevel = inventory.ReorderLevel,
            LastUpdated = inventory.LastUpdated
        };
    }
}