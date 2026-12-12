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

public class CartIntegrationTests : IClassFixture<ProductServiceFactory>
{
    private readonly ProductServiceFactory _factory;

    private const string JwtKey =
        "IntegrationTestSigningKey-2026-Product-Service";

    private const string JwtIssuer = "ProductIntegrationTests";
    private const string JwtAudience = "ProductIntegrationTests";

    public CartIntegrationTests(ProductServiceFactory factory)
    {
        _factory = factory;
    }

    private static string GenerateToken(int userId)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, "Test Customer"),
            new Claim(ClaimTypes.Role, "Customer")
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

    private HttpClient CreateCustomerClient(int userId)
    {
        var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", GenerateToken(userId));

        return client;
    }

    private static int NewUserId()
    {
        return Random.Shared.Next(10000, int.MaxValue);
    }

    private async Task<int> SeedProductAsync(int stock = 10)
    {
        using var scope = _factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ProductDbContext>();

        var category = new Category
        {
            CategoryName = $"Cart Category {Guid.NewGuid():N}",
            Description = "Cart integration test"
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var product = new Product
        {
            ProductName = $"Cart Product {Guid.NewGuid():N}",
            Description = "Cart integration test product",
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
            ReorderLevel = 2,
            LastUpdated = DateTime.UtcNow
        });

        await db.SaveChangesAsync();

        return product.ProductId;
    }

    private async Task<int> AddItemAndGetCartItemIdAsync(
        HttpClient client, int productId, int quantity)
    {
        var response = await client.PostAsJsonAsync(
            "/api/Cart/items",
            new { ProductId = productId, Quantity = quantity });

        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return document.RootElement
            .GetProperty("cart")
            .GetProperty("items")[0]
            .GetProperty("cartItemId")
            .GetInt32();
    }

    [Fact]
    public async Task GetCart_AnonymousUser_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/Cart");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCart_AuthenticatedCustomer_ReturnsOk()
    {
        using var client = CreateCustomerClient(NewUserId());

        var response = await client.GetAsync("/api/Cart");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AddToCart_ValidProductAndQuantity_ReturnsOk()
    {
        var productId = await SeedProductAsync();
        using var client = CreateCustomerClient(NewUserId());

        var response = await client.PostAsJsonAsync(
            "/api/Cart/items",
            new { ProductId = productId, Quantity = 2 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            2,
            body.GetProperty("cart").GetProperty("items")[0]
                .GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task AddToCart_ZeroQuantity_ReturnsBadRequest()
    {
        var productId = await SeedProductAsync();
        using var client = CreateCustomerClient(NewUserId());

        var response = await client.PostAsJsonAsync(
            "/api/Cart/items",
            new { ProductId = productId, Quantity = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddToCart_QuantityExceedsStock_ReturnsBadRequest()
    {
        var productId = await SeedProductAsync(stock: 5);
        using var client = CreateCustomerClient(NewUserId());

        var response = await client.PostAsJsonAsync(
            "/api/Cart/items",
            new { ProductId = productId, Quantity = 6 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddToCart_NonExistingProduct_ReturnsBadRequest()
    {
        using var client = CreateCustomerClient(NewUserId());

        var response = await client.PostAsJsonAsync(
            "/api/Cart/items",
            new { ProductId = 999999, Quantity = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateCartItem_ValidQuantity_ReturnsOk()
    {
        var productId = await SeedProductAsync();
        using var client = CreateCustomerClient(NewUserId());

        var cartItemId = await AddItemAndGetCartItemIdAsync(
            client, productId, 2);

        var response = await client.PutAsJsonAsync(
            $"/api/Cart/items/{cartItemId}",
            new { Quantity = 4 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            4,
            body.GetProperty("cart").GetProperty("items")[0]
                .GetProperty("quantity").GetInt32());
    }

    [Fact]
    public async Task UpdateCartItem_QuantityExceedsStock_ReturnsBadRequest()
    {
        var productId = await SeedProductAsync(stock: 5);
        using var client = CreateCustomerClient(NewUserId());

        var cartItemId = await AddItemAndGetCartItemIdAsync(
            client, productId, 2);

        var response = await client.PutAsJsonAsync(
            $"/api/Cart/items/{cartItemId}",
            new { Quantity = 6 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateCartItem_OtherCustomersCartItem_ReturnsBadRequest()
    {
        var productId = await SeedProductAsync();

        using var firstCustomer = CreateCustomerClient(NewUserId());
        using var secondCustomer = CreateCustomerClient(NewUserId());

        var cartItemId = await AddItemAndGetCartItemIdAsync(
            firstCustomer, productId, 2);

        var response = await secondCustomer.PutAsJsonAsync(
            $"/api/Cart/items/{cartItemId}",
            new { Quantity = 3 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RemoveCartItem_ValidItem_ReturnsOk()
    {
        var productId = await SeedProductAsync();
        using var client = CreateCustomerClient(NewUserId());

        var cartItemId = await AddItemAndGetCartItemIdAsync(
            client, productId, 2);

        var response = await client.DeleteAsync(
            $"/api/Cart/items/{cartItemId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RemoveCartItem_OtherCustomersItem_ReturnsNotFound()
    {
        var productId = await SeedProductAsync();

        using var firstCustomer = CreateCustomerClient(NewUserId());
        using var secondCustomer = CreateCustomerClient(NewUserId());

        var cartItemId = await AddItemAndGetCartItemIdAsync(
            firstCustomer, productId, 1);

        var response = await secondCustomer.DeleteAsync(
            $"/api/Cart/items/{cartItemId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
