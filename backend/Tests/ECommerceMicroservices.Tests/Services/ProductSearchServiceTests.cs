
using Moq;
using ProductService.Api.DTOs;
using ProductService.Api.Entities;
using ProductService.Api.Repositories;
using ProductService.Api.Services;

namespace ECommerceMicroservices.Tests.Services;

public class ProductSearchServiceTests
{
    private readonly Mock<IProductRepository> _repository = new();

    private ProductService.Api.Services.ProductService CreateService()
        => new(_repository.Object);

    [Fact]
    public async Task SearchAsync_ValidSearch_ReturnsProductsAndTotalRecords()
    {
        var products = new List<Product>
        {
            new()
            {
                ProductId = 1,
                ProductName = "Laptop",
                Price = 50000,
                CategoryId = 1
            }
        };

        var search = new ProductSearchDto
        {
            Keyword = "Laptop",
            CategoryId = 1,
            MinPrice = 10000,
            MaxPrice = 60000,
            SortBy = "price",
            SortOrder = "asc",
            PageNumber = 1,
            PageSize = 10
        };

        _repository.Setup(r => r.SearchAsync(search))
            .ReturnsAsync((products, 1));

        var result = await CreateService().SearchAsync(search);

        Assert.Single(result.Products);
        Assert.Equal(1, result.TotalRecords);
        Assert.Equal("Laptop", result.Products[0].ProductName);

        _repository.Verify(r => r.SearchAsync(search), Times.Once);
    }

    [Fact]
    public async Task SearchAsync_NoMatchingProducts_ReturnsEmptyList()
    {
        var search = new ProductSearchDto
        {
            Keyword = "UnknownProduct",
            PageNumber = 1,
            PageSize = 10
        };

        _repository.Setup(r => r.SearchAsync(search))
            .ReturnsAsync((new List<Product>(), 0));

        var result = await CreateService().SearchAsync(search);

        Assert.Empty(result.Products);
        Assert.Equal(0, result.TotalRecords);
    }
}
