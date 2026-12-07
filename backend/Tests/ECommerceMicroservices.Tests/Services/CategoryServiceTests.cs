using Moq;
using ProductService.Api.Entities;
using ProductService.Api.Repositories;
using ProductService.Api.Services;

namespace ECommerceMicroservices.Tests.Services;

public class CategoryServiceTests
{
    private readonly Mock<ICategoryRepository> _repository = new();
    private CategoryService CreateService() => new(_repository.Object);

    [Fact]
    public async Task CreateAsync_ValidCategory_ReturnsSuccess()
    {
        _repository.Setup(r => r.ExistsByNameAsync("Electronics", null))
            .ReturnsAsync(false);

        var result = await CreateService()
            .CreateAsync("Electronics", "Electronic items");

        Assert.True(result.Success);
        Assert.Equal("Electronics", result.Category!.CategoryName);
        _repository.Verify(r => r.AddAsync(It.IsAny<Category>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_DuplicateCategory_ReturnsFailure()
    {
        _repository.Setup(r => r.ExistsByNameAsync("Electronics", null))
            .ReturnsAsync(true);

        var result = await CreateService()
            .CreateAsync("Electronics", null);

        Assert.False(result.Success);
        Assert.Contains("already exists", result.Message);
    }

    [Fact]
    public async Task CreateAsync_EmptyName_ReturnsFailure()
    {
        var result = await CreateService().CreateAsync(" ", null);

        Assert.False(result.Success);
        Assert.Equal("Category name is required.", result.Message);
    }

    [Fact]
    public async Task UpdateAsync_MissingCategory_ReturnsFailure()
    {
        _repository.Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((Category?)null);

        var result = await CreateService()
            .UpdateAsync(10, "Fashion", null);

        Assert.False(result.Success);
        Assert.Equal("Category not found.", result.Message);
    }

    [Fact]
    public async Task DeleteAsync_CategoryWithProducts_ReturnsFailure()
    {
        var category = new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics",
            Products = new List<Product> { new() }
        };

        _repository.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(category);

        var result = await CreateService().DeleteAsync(1);

        Assert.False(result.Success);
        _repository.Verify(r => r.DeleteAsync(It.IsAny<Category>()), Times.Never);
    }
}
