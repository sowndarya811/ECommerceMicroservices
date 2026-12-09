
using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;
using ProductService.Api.DTOs;
using ProductService.Api.Entities;
using ProductService.Api.Repositories;

namespace ECommerceMicroservices.Tests.Repositories;

public class ProductRepositoryTests
{
    private static async Task<(ProductDbContext Context, ProductRepository Repository)>
        CreateRepositoryAsync()
    {
        var options = new DbContextOptionsBuilder<ProductDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new ProductDbContext(options);

        var category1 = new Category
        {
            CategoryId = 1,
            CategoryName = "Electronics"
        };

        var category2 = new Category
        {
            CategoryId = 2,
            CategoryName = "Accessories"
        };

        context.Categories.AddRange(category1, category2);

        context.Products.AddRange(
            new Product
            {
                ProductId = 1,
                ProductName = "Laptop",
                Description = "Gaming laptop",
                Price = 50000,
                CategoryId = 1,
                Category = category1,
                StockQuantity = 10,
                IsActive = true,
                CreatedAt = new DateTime(2026, 1, 1)
            },
            new Product
            {
                ProductId = 2,
                ProductName = "Mobile",
                Description = "Android smartphone",
                Price = 20000,
                CategoryId = 1,
                Category = category1,
                StockQuantity = 20,
                IsActive = true,
                CreatedAt = new DateTime(2026, 2, 1)
            },
            new Product
            {
                ProductId = 3,
                ProductName = "Headphones",
                Description = "Wireless audio device",
                Price = 3000,
                CategoryId = 2,
                Category = category2,
                StockQuantity = 15,
                IsActive = true,
                CreatedAt = new DateTime(2026, 3, 1)
            },
            new Product
            {
                ProductId = 4,
                ProductName = "Old Laptop",
                Description = "Inactive product",
                Price = 10000,
                CategoryId = 1,
                Category = category1,
                StockQuantity = 0,
                IsActive = false,
                CreatedAt = new DateTime(2025, 1, 1)
            });

        await context.SaveChangesAsync();

        return (context, new ProductRepository(context));
    }

    [Fact]
    public async Task SearchAsync_KeywordInProductName_ReturnsMatchingProducts()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                Keyword = "Laptop"
            });

            Assert.Single(result.Products);
            Assert.Equal("Laptop", result.Products[0].ProductName);
            Assert.Equal(1, result.TotalRecords);
        }
    }

    [Fact]
    public async Task SearchAsync_KeywordInDescription_ReturnsMatchingProducts()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                Keyword = "Android"
            });

            Assert.Single(result.Products);
            Assert.Equal("Mobile", result.Products[0].ProductName);
        }
    }

    [Fact]
    public async Task SearchAsync_CategoryFilter_ReturnsOnlySelectedCategory()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                CategoryId = 1
            });

            Assert.Equal(2, result.TotalRecords);
            Assert.All(result.Products, p => Assert.Equal(1, p.CategoryId));
        }
    }

    [Fact]
    public async Task SearchAsync_MinimumPrice_ReturnsProductsAboveMinimum()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                MinPrice = 20000
            });

            Assert.Equal(2, result.TotalRecords);
            Assert.All(result.Products, p => Assert.True(p.Price >= 20000));
        }
    }

    [Fact]
    public async Task SearchAsync_MaximumPrice_ReturnsProductsBelowMaximum()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                MaxPrice = 20000
            });

            Assert.Equal(2, result.TotalRecords);
            Assert.All(result.Products, p => Assert.True(p.Price <= 20000));
        }
    }

    [Fact]
    public async Task SearchAsync_PriceRange_ReturnsProductsWithinRange()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                MinPrice = 3000,
                MaxPrice = 20000
            });

            Assert.Equal(2, result.TotalRecords);
            Assert.All(result.Products,
                p => Assert.InRange(p.Price, 3000, 20000));
        }
    }

    [Fact]
    public async Task SearchAsync_PriceAscending_SortsCorrectly()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                SortBy = "price",
                SortOrder = "asc"
            });

            Assert.Equal(
                new[] { 3000m, 20000m, 50000m },
                result.Products.Select(p => p.Price).ToArray());
        }
    }

    [Fact]
    public async Task SearchAsync_PriceDescending_SortsCorrectly()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                SortBy = "price",
                SortOrder = "desc"
            });

            Assert.Equal(
                new[] { 50000m, 20000m, 3000m },
                result.Products.Select(p => p.Price).ToArray());
        }
    }

    [Fact]
    public async Task SearchAsync_NameAscending_SortsCorrectly()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                SortBy = "name",
                SortOrder = "asc"
            });

            Assert.Equal(
                new[] { "Headphones", "Laptop", "Mobile" },
                result.Products.Select(p => p.ProductName).ToArray());
        }
    }

    [Fact]
    public async Task SearchAsync_DateDescending_SortsCorrectly()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                SortBy = "date",
                SortOrder = "desc"
            });

            Assert.Equal("Headphones", result.Products[0].ProductName);
            Assert.Equal("Mobile", result.Products[1].ProductName);
            Assert.Equal("Laptop", result.Products[2].ProductName);
        }
    }

    [Fact]
    public async Task SearchAsync_Pagination_ReturnsCorrectPage()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                SortBy = "price",
                SortOrder = "asc",
                PageNumber = 2,
                PageSize = 1
            });

            Assert.Single(result.Products);
            Assert.Equal("Mobile", result.Products[0].ProductName);
            Assert.Equal(3, result.TotalRecords);
        }
    }

    [Fact]
    public async Task SearchAsync_Pagination_ReturnsTotalRecordsBeforePaging()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                PageNumber = 1,
                PageSize = 2
            });

            Assert.Equal(2, result.Products.Count);
            Assert.Equal(3, result.TotalRecords);
        }
    }

    [Fact]
    public async Task SearchAsync_InactiveProducts_ExcludesInactiveProducts()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto());

            Assert.Equal(3, result.TotalRecords);
            Assert.DoesNotContain(
                result.Products,
                p => p.ProductName == "Old Laptop");
        }
    }

    [Fact]
    public async Task SearchAsync_NoMatchingProducts_ReturnsEmptyResult()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                Keyword = "UnknownProduct"
            });

            Assert.Empty(result.Products);
            Assert.Equal(0, result.TotalRecords);
        }
    }

    [Fact]
    public async Task SearchAsync_InvalidPageNumber_UsesFirstPage()
    {
        var (context, repository) = await CreateRepositoryAsync();

        await using (context)
        {
            var result = await repository.SearchAsync(new ProductSearchDto
            {
                PageNumber = 0,
                PageSize = 2,
                SortBy = "price",
                SortOrder = "asc"
            });

            Assert.Equal(2, result.Products.Count);
            Assert.Equal("Headphones", result.Products[0].ProductName);
        }
    }
}
