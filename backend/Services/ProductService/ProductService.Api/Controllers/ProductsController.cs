
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.Api.DTOs;
using ProductService.Api.Services;

namespace ProductService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _service;

    public ProductsController(IProductService service)
    {
        _service = service;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetProducts()
    {
        var products = await _service.GetAllAsync();
        return Ok(products.Select(ToDto));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetProduct(int id)
    {
        var product = await _service.GetByIdAsync(id);

        if (product is null)
            return NotFound(new { message = "Product not found." });

        return Ok(ToDto(product));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateProduct(ProductCreateDto dto)
    {
        var result = await _service.CreateAsync(
            dto.ProductName, dto.Description, dto.Price, dto.CategoryId);

        if (!result.Success)
            return result.Message == "Category not found."
                ? BadRequest(new { message = result.Message })
                : result.Message.Contains("already exists")
                    ? Conflict(new { message = result.Message })
                    : BadRequest(new { message = result.Message });

        var product = result.Product!;

        return CreatedAtAction(
            nameof(GetProduct),
            new { id = product.ProductId },
            ToDto(product));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateProduct(
        int id, ProductCreateDto dto)
    {
        var result = await _service.UpdateAsync(
            id, dto.ProductName, dto.Description, dto.Price, dto.CategoryId);

        if (!result.Success)
        {
            if (result.Message == "Product not found.")
                return NotFound(new { message = result.Message });

            return result.Message.Contains("already exists")
                ? Conflict(new { message = result.Message })
                : BadRequest(new { message = result.Message });
        }

        return Ok(ToDto(result.Product!));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var result = await _service.DeleteAsync(id);

        if (!result.Success)
            return NotFound(new { message = result.Message });

        return NoContent();
    }

    private static ProductResponseDto ToDto(
        ProductService.Api.Entities.Product product)
    {
        return new ProductResponseDto
        {
            ProductId = product.ProductId,
            ProductName = product.ProductName,
            Description = product.Description,
            Price = product.Price,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.CategoryName ?? string.Empty,
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt
        };
    }
}
