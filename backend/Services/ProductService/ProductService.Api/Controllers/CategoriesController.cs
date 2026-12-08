
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.Api.DTOs;
using ProductService.Api.Services;

namespace ProductService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _service;

    public CategoriesController(ICategoryService service)
    {
        _service = service;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await _service.GetAllAsync();

        return Ok(categories.Select(c => new CategoryResponseDto
        {
            CategoryId = c.CategoryId,
            CategoryName = c.CategoryName,
            Description = c.Description,
            ProductCount = c.Products.Count
        }));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetCategory(int id)
    {
        var category = await _service.GetByIdAsync(id);

        if (category is null)
            return NotFound(new { message = "Category not found." });

        return Ok(new CategoryResponseDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description,
            ProductCount = category.Products.Count
        });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateCategory(CategoryCreateDto dto)
    {
        var result = await _service.CreateAsync(
            dto.CategoryName, dto.Description);

        if (!result.Success)
            return result.Message.Contains("already exists")
                ? Conflict(new { message = result.Message })
                : BadRequest(new { message = result.Message });

        var category = result.Category!;

        return CreatedAtAction(nameof(GetCategory),
            new { id = category.CategoryId },
            new CategoryResponseDto
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName,
                Description = category.Description,
                ProductCount = 0
            });
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateCategory(
        int id, CategoryCreateDto dto)
    {
        var result = await _service.UpdateAsync(
            id, dto.CategoryName, dto.Description);

        if (!result.Success)
        {
            if (result.Message == "Category not found.")
                return NotFound(new { message = result.Message });

            return result.Message.Contains("already exists")
                ? Conflict(new { message = result.Message })
                : BadRequest(new { message = result.Message });
        }

        var category = result.Category!;

        return Ok(new CategoryResponseDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description,
            ProductCount = category.Products.Count
        });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var result = await _service.DeleteAsync(id);

        if (!result.Success)
        {
            if (result.Message == "Category not found.")
                return NotFound(new { message = result.Message });

            return Conflict(new { message = result.Message });
        }

        return NoContent();
    }
}
