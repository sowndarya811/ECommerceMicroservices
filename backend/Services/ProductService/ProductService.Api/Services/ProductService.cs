
using ProductService.Api.DTOs;
using ProductService.Api.Entities;
using ProductService.Api.Repositories;

namespace ProductService.Api.Services;

public interface IProductService
{
    Task<List<Product>> GetAllAsync();
    Task<Product?> GetByIdAsync(int id);

    Task<(List<Product> Products, int TotalRecords)> SearchAsync(
        ProductSearchDto search);

    Task<(bool Success, string Message, Product? Product)> CreateAsync(
        string name, string? description, decimal price, int categoryId);

    Task<(bool Success, string Message, Product? Product)> UpdateAsync(
        int id, string name, string? description, decimal price, int categoryId);

    Task<(bool Success, string Message)> DeleteAsync(int id);
}

public class ProductService : IProductService
{
    private readonly IProductRepository _repository;

    public ProductService(IProductRepository repository)
    {
        _repository = repository;
    }

    public Task<List<Product>> GetAllAsync()
        => _repository.GetAllAsync();

    public Task<Product?> GetByIdAsync(int id)
        => _repository.GetByIdAsync(id);

    public Task<(List<Product> Products, int TotalRecords)> SearchAsync(
        ProductSearchDto search)
    {
        return _repository.SearchAsync(search);
    }

    public async Task<(bool Success, string Message, Product? Product)> CreateAsync(
        string name, string? description, decimal price, int categoryId)
    {
        if (string.IsNullOrWhiteSpace(name))
            return (false, "Product name is required.", null);

        if (price < 0)
            return (false, "Price cannot be negative.", null);

        if (!await _repository.CategoryExistsAsync(categoryId))
            return (false, "Category not found.", null);

        name = name.Trim();

        if (await _repository.ExistsByNameAsync(name, categoryId))
            return (false, "Product already exists in this category.", null);

        var product = new Product
        {
            ProductName = name,
            Description = description,
            Price = price,
            CategoryId = categoryId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(product);

        return (true, "Product created successfully.", product);
    }

    public async Task<(bool Success, string Message, Product? Product)> UpdateAsync(
        int id, string name, string? description, decimal price, int categoryId)
    {
        if (string.IsNullOrWhiteSpace(name))
            return (false, "Product name is required.", null);

        if (price < 0)
            return (false, "Price cannot be negative.", null);

        var product = await _repository.GetByIdAsync(id);

        if (product is null)
            return (false, "Product not found.", null);

        if (!await _repository.CategoryExistsAsync(categoryId))
            return (false, "Category not found.", null);

        name = name.Trim();

        if (await _repository.ExistsByNameAsync(name, categoryId, id))
            return (false, "Product already exists in this category.", null);

        product.ProductName = name;
        product.Description = description;
        product.Price = price;
        product.CategoryId = categoryId;

        await _repository.SaveAsync();

        return (true, "Product updated successfully.", product);
    }

    public async Task<(bool Success, string Message)> DeleteAsync(int id)
    {
        var product = await _repository.GetByIdAsync(id);

        if (product is null)
            return (false, "Product not found.");

        product.IsActive = false;
        await _repository.SaveAsync();

        return (true, "Product deleted successfully.");
    }
}
