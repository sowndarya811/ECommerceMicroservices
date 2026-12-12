using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using ProductService.Api.Data;
using ProductService.Api.Entities;

namespace ECommerceMicroservices.Tests.Integration;

public class InventoryIntegrationTests : IClassFixture<ProductServiceFactory>
{
    private readonly ProductServiceFactory _factory;

    private const string JwtKey =
        "IntegrationTestSigningKey-2026-Product-Service";

    private const string JwtIssuer = "ProductIntegrationTests";
    private const string JwtAudience = "ProductIntegrationTests";

    public InventoryIntegrationTests(ProductServiceFactory factory)
    {
        _factory = factory;
    }

    private static string GenerateToken(string role, int userId = 10001)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, "Integration Test User"),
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

    private HttpClient CreateClient(string? role = null)
    {
        var client = _factory.CreateClient();

        if (role is not null)
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", GenerateToken(role));
        }

        return client;
    }

    private async Task<int> SeedProductAsync(
        int stock = 10, int reorderLevel = 5)
    {
        using var scope = _factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ProductDbContext>();

        var category = new Category
        {
            CategoryName = $"Inventory Category {Guid.NewGuid():N}",
            Description = "Inventory integration test"
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var product = new Product
        {
            ProductName = $"Inventory Product {Guid.NewGuid():N}",
            Description = "Inventory integration test product",
            Price = 100,
            CategoryId = category.CategoryId,
            StockQuantity = stock,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        db.Products.Add(product);
        await db.SaveChangesAsync();

        db.Inventories.Add(new Inventory
        {
            ProductId = product.ProductId,
            AvailableStock = stock,
            ReorderLevel = reorderLevel,
            LastUpdated = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        return product.ProductId;
    }

    [Fact]
    public async Task GetAll_AnonymousUser_ReturnsUnauthorized()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/Inventory");

        Assert.Equal(
            HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_Customer_ReturnsForbidden()
    {
        using var client = CreateClient("Customer");

        var response = await client.GetAsync("/api/Inventory");

        Assert.Equal(
            HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_Admin_ReturnsOk()
    {
        await SeedProductAsync();
        using var client = CreateClient("Admin");

        var response = await client.GetAsync("/api/Inventory");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var inventory =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(inventory.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task GetByProductId_ExistingInventory_ReturnsOk()
    {
        var productId = await SeedProductAsync();
        using var client = CreateClient("Admin");

        var response = await client.GetAsync(
            $"/api/Inventory/{productId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            productId, body.GetProperty("productId").GetInt32());

        Assert.Equal(
            10, body.GetProperty("availableStock").GetInt32());
    }

    [Fact]
    public async Task GetByProductId_NonExistingInventory_ReturnsNotFound()
    {
        using var client = CreateClient("Admin");

        var response = await client.GetAsync("/api/Inventory/999999");

        Assert.Equal(
            HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetByProductId_InvalidId_ReturnsBadRequest()
    {
        using var client = CreateClient("Admin");

        var response = await client.GetAsync("/api/Inventory/0");

        Assert.Equal(
            HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetLowStock_ReturnsLowStockItems()
    {
        await SeedProductAsync(stock: 3, reorderLevel: 5);
        using var client = CreateClient("Admin");

        var response = await client.GetAsync(
            "/api/Inventory/low-stock");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains(
            items.EnumerateArray(),
            item => item.GetProperty("availableStock").GetInt32() == 3);
    }

    [Fact]
    public async Task GetOutOfStock_ReturnsOutOfStockItems()
    {
        await SeedProductAsync(stock: 0, reorderLevel: 5);
        using var client = CreateClient("Admin");

        var response = await client.GetAsync(
            "/api/Inventory/out-of-stock");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains(
            items.EnumerateArray(),
            item => item.GetProperty("availableStock").GetInt32() == 0);
    }

    [Fact]
    public async Task AdjustStock_Increase_UpdatesInventoryAndProduct()
    {
        var productId = await SeedProductAsync(stock: 10);
        using var client = CreateClient("Admin");

        var response = await client.PutAsJsonAsync(
            $"/api/Inventory/{productId}/adjust",
            new { Quantity = 5, AdjustmentType = "increase" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            15,
            body.GetProperty("inventory")
                .GetProperty("availableStock").GetInt32());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();

        var product = await db.Products
            .Include(p => p.Inventory)
            .FirstAsync(p => p.ProductId == productId);

        Assert.Equal(15, product.StockQuantity);
        Assert.Equal(15, product.Inventory.AvailableStock);
    }

    [Fact]
    public async Task AdjustStock_Decrease_UpdatesInventoryAndProduct()
    {
        var productId = await SeedProductAsync(stock: 10);
        using var client = CreateClient("Admin");

        var response = await client.PutAsJsonAsync(
            $"/api/Inventory/{productId}/adjust",
            new { Quantity = 4, AdjustmentType = "decrease" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            6,
            body.GetProperty("inventory")
                .GetProperty("availableStock").GetInt32());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();

        var product = await db.Products
            .Include(p => p.Inventory)
            .FirstAsync(p => p.ProductId == productId);

        Assert.Equal(6, product.StockQuantity);
        Assert.Equal(6, product.Inventory.AvailableStock);
    }

    [Fact]
    public async Task AdjustStock_DecreaseMoreThanAvailable_ReturnsBadRequest()
    {
        var productId = await SeedProductAsync(stock: 5);
        using var client = CreateClient("Admin");

        var response = await client.PutAsJsonAsync(
            $"/api/Inventory/{productId}/adjust",
            new { Quantity = 6, AdjustmentType = "decrease" });

        Assert.Equal(
            HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AdjustStock_ZeroQuantity_ReturnsBadRequest()
    {
        var productId = await SeedProductAsync();
        using var client = CreateClient("Admin");

        var response = await client.PutAsJsonAsync(
            $"/api/Inventory/{productId}/adjust",
            new { Quantity = 0, AdjustmentType = "increase" });

        Assert.Equal(
            HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AdjustStock_InvalidAdjustmentType_ReturnsBadRequest()
    {
        var productId = await SeedProductAsync();
        using var client = CreateClient("Admin");

        var response = await client.PutAsJsonAsync(
            $"/api/Inventory/{productId}/adjust",
            new { Quantity = 2, AdjustmentType = "invalid" });

        Assert.Equal(
            HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AdjustStock_NonExistingInventory_ReturnsNotFound()
    {
        using var client = CreateClient("Admin");

        var response = await client.PutAsJsonAsync(
            "/api/Inventory/999999/adjust",
            new { Quantity = 2, AdjustmentType = "increase" });

        Assert.Equal(
            HttpStatusCode.NotFound, response.StatusCode);
    }
}
