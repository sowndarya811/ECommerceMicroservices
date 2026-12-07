using ProductService.Api.Entities;
using ProductService.Api.Repositories;

namespace ProductService.Api.Services;

public interface ICategoryService
{
    Task<List<Category>> GetAllAsync();
    Task<Category?> GetByIdAsync(int id);
    Task<(bool Success, string Message, Category? Category)> CreateAsync(
        string name, string? description);
    Task<(bool Success, string Message, Category? Category)> UpdateAsync(
        int id, string name, string? description);
    Task<(bool Success, string Message)> DeleteAsync(int id);
}

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _repository;

    public CategoryService(ICategoryRepository repository)
    {
        _repository = repository;
    }

    public Task<List<Category>> GetAllAsync()
        => _repository.GetAllAsync();

    public Task<Category?> GetByIdAsync(int id)
        => _repository.GetByIdAsync(id);

    public async Task<(bool Success, string Message, Category? Category)> CreateAsync(
        string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            return (false, "Category name is required.", null);

        name = name.Trim();

        if (await _repository.ExistsByNameAsync(name))
            return (false, "Category already exists.", null);

        var category = new Category
        {
            CategoryName = name,
            Description = description
        };

        await _repository.AddAsync(category);

        return (true, "Category created successfully.", category);
    }

    public async Task<(bool Success, string Message, Category? Category)> UpdateAsync(
        int id, string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            return (false, "Category name is required.", null);

        var category = await _repository.GetByIdAsync(id);

        if (category is null)
            return (false, "Category not found.", null);

        name = name.Trim();

        if (await _repository.ExistsByNameAsync(name, id))
            return (false, "Category already exists.", null);

        category.CategoryName = name;
        category.Description = description;

        await _repository.SaveAsync();

        return (true, "Category updated successfully.", category);
    }

    public async Task<(bool Success, string Message)> DeleteAsync(int id)
    {
        var category = await _repository.GetByIdAsync(id);

        if (category is null)
            return (false, "Category not found.");

        if (category.Products.Count > 0)
            return (false, "Cannot delete a category that contains products.");

        await _repository.DeleteAsync(category);

        return (true, "Category deleted successfully.");
    }
}

