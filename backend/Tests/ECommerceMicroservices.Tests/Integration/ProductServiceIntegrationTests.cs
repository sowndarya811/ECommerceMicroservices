using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ProductService.Api.Data;
using ProductService.Api.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceMicroservices.Tests.Integration;

public class ProductServiceIntegrationTests
    : IClassFixture<ProductServiceFactory>
{
    private readonly ProductServiceFactory _factory;
    private readonly HttpClient _client;

    private const string JwtKey =
        "IntegrationTestSigningKey-2026-Product-Service";

    private const string JwtIssuer = "ProductIntegrationTests";
    private const string JwtAudience = "ProductIntegrationTests";

    public ProductServiceIntegrationTests(ProductServiceFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static string GenerateToken(int userId, string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, $"Test {role}"),
            new Claim(ClaimTypes.Role, role)
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(JwtKey));

        var credentials = new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: JwtIssuer,
            audience: JwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private HttpClient CreateAuthenticatedClient(
        int userId, string role)
    {
        var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", GenerateToken(userId, role));

        return client;
    }

    private async Task<(int CategoryId, int ProductId)> SeedProductAsync()
    {
        using var scope = _factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();

        var category = new Category
        {
            CategoryName = $"Test Category {Guid.NewGuid():N}",
            Description = "Integration test category"
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var product = new Product
        {
            ProductName = $"Test Product {Guid.NewGuid():N}",
            Description = "Integration test product",
            Price = 100,
            CategoryId = category.CategoryId,
            StockQuantity = 10,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        db.Products.Add(product);
        await db.SaveChangesAsync();

        var inventory = new Inventory
        {
            ProductId = product.ProductId,
            AvailableStock = 10,
            ReorderLevel = 2,
            LastUpdated = DateTime.UtcNow
        };

        db.Inventories.Add(inventory);
        await db.SaveChangesAsync();

        return (category.CategoryId, product.ProductId);
    }

    [Fact]
    public async Task GetProducts_AnonymousUser_ReturnsOk()
    {
        await SeedProductAsync();

        var response = await _client.GetAsync("/api/Products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var products = await response.Content.ReadFromJsonAsync<
            List<ProductResponseTestDto>>();

        Assert.NotNull(products);
        Assert.NotEmpty(products);
    }

    [Fact]
    public async Task GetProduct_ExistingId_ReturnsOk()
    {
        var (_, productId) = await SeedProductAsync();

        var response = await _client.GetAsync(
            $"/api/Products/{productId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetProduct_NonExistingId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/Products/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SearchProducts_ValidRequest_ReturnsOk()
    {
        await SeedProductAsync();

        var response = await _client.GetAsync(
            "/api/Products/search?pageNumber=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SearchProducts_NegativeMinPrice_ReturnsBadRequest()
    {
        var response = await _client.GetAsync(
            "/api/Products/search?minPrice=-10");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SearchProducts_MinPriceGreaterThanMaxPrice_ReturnsBadRequest()
    {
        var response = await _client.GetAsync(
            "/api/Products/search?minPrice=500&maxPrice=100");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetCategories_AnonymousUser_ReturnsOk()
    {
        await SeedProductAsync();

        var response = await _client.GetAsync("/api/Categories");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetCategory_NonExistingId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/Categories/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_AnonymousUser_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/Products",
            new
            {
                ProductName = "Unauthorized Product",
                Description = "Test",
                Price = 100,
                CategoryId = 1
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_CustomerUser_ReturnsForbidden()
    {
        using var client = CreateAuthenticatedClient(101, "Customer");

        var response = await client.PostAsJsonAsync(
            "/api/Products",
            new
            {
                ProductName = "Customer Product",
                Description = "Test",
                Price = 100,
                CategoryId = 1
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateProduct_AdminUser_ReturnsCreated()
    {
        var (categoryId, _) = await SeedProductAsync();

        using var client = CreateAuthenticatedClient(102, "Admin");

        var response = await client.PostAsJsonAsync(
            "/api/Products",
            new
            {
                ProductName = $"Admin Product {Guid.NewGuid():N}",
                Description = "Created through integration test",
                Price = 250,
                CategoryId = categoryId
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task CreateCategory_AnonymousUser_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/Categories",
            new
            {
                CategoryName = "Unauthorized Category",
                Description = "Test"
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateCategory_CustomerUser_ReturnsForbidden()
    {
        using var client = CreateAuthenticatedClient(103, "Customer");

        var response = await client.PostAsJsonAsync(
            "/api/Categories",
            new
            {
                CategoryName = "Customer Category",
                Description = "Test"
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateCategory_AdminUser_ReturnsCreated()
    {
        using var client = CreateAuthenticatedClient(104, "Admin");

        var response = await client.PostAsJsonAsync(
            "/api/Categories",
            new
            {
                CategoryName = $"Admin Category {Guid.NewGuid():N}",
                Description = "Created through integration test"
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private sealed class ProductResponseTestDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
    }
}
