using Moq;
using ProductService.Api.Entities;
using ProductService.Api.Repositories;
using ProductService.Api.Services;

namespace ECommerceMicroservices.Tests.Services;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _repository = new();
    private ProductService.Api.Services.ProductService CreateService()
        => new(_repository.Object);

    [Fact]
    public async Task CreateAsync_ValidProduct_ReturnsSuccess()
    {
        _repository.Setup(r => r.CategoryExistsAsync(1))
            .ReturnsAsync(true);

        _repository.Setup(r => r.ExistsByNameAsync("Laptop", 1, null))
            .ReturnsAsync(false);

        var result = await CreateService()
            .CreateAsync("Laptop", "Gaming laptop", 55000, 1);

        Assert.True(result.Success);
        Assert.Equal("Laptop", result.Product!.ProductName);
        Assert.Equal(55000, result.Product.Price);
        _repository.Verify(r => r.AddAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_NegativePrice_ReturnsFailure()
    {
        var result = await CreateService()
            .CreateAsync("Laptop", null, -100, 1);

        Assert.False(result.Success);
        Assert.Equal("Price cannot be negative.", result.Message);
    }

    [Fact]
    public async Task CreateAsync_MissingCategory_ReturnsFailure()
    {
        _repository.Setup(r => r.CategoryExistsAsync(99))
            .ReturnsAsync(false);

        var result = await CreateService()
            .CreateAsync("Laptop", null, 50000, 99);

        Assert.False(result.Success);
        Assert.Equal("Category not found.", result.Message);
    }

    [Fact]
    public async Task CreateAsync_DuplicateProduct_ReturnsFailure()
    {
        _repository.Setup(r => r.CategoryExistsAsync(1))
            .ReturnsAsync(true);

        _repository.Setup(r => r.ExistsByNameAsync("Laptop", 1, null))
            .ReturnsAsync(true);

        var result = await CreateService()
            .CreateAsync("Laptop", null, 50000, 1);

        Assert.False(result.Success);
        Assert.Contains("already exists", result.Message);
    }

    [Fact]
    public async Task CreateAsync_EmptyProductName_ReturnsFailure()
    {
        var result = await CreateService()
            .CreateAsync(" ", null, 1000, 1);

        Assert.False(result.Success);
        Assert.Equal("Product name is required.", result.Message);
    }

    [Fact]
    public async Task DeleteAsync_MissingProduct_ReturnsFailure()
    {
        _repository.Setup(r => r.GetByIdAsync(10))
            .ReturnsAsync((Product?)null);

        var result = await CreateService().DeleteAsync(10);

        Assert.False(result.Success);
        Assert.Equal("Product not found.", result.Message);
    }
}
