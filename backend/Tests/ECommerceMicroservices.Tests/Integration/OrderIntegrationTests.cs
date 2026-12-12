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

public class OrderIntegrationTests : IClassFixture<ProductServiceFactory>
{
    private readonly ProductServiceFactory _factory;

    private const string JwtKey =
        "IntegrationTestSigningKey-2026-Product-Service";

    private const string JwtIssuer = "ProductIntegrationTests";
    private const string JwtAudience = "ProductIntegrationTests";

    public OrderIntegrationTests(ProductServiceFactory factory)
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
            CategoryName = $"Order Category {Guid.NewGuid():N}",
            Description = "Order integration test"
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var product = new Product
        {
            ProductName = $"Order Product {Guid.NewGuid():N}",
            Description = "Order integration test product",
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

    private async Task AddCartItemAsync(
        HttpClient client, int productId, int quantity)
    {
        var response = await client.PostAsJsonAsync(
            "/api/Cart/items",
            new { ProductId = productId, Quantity = quantity });

        response.EnsureSuccessStatusCode();
    }

    private async Task<int> CheckoutAndGetOrderIdAsync(
        HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/Orders/checkout",
            new
            {
                DeliveryAddress = "123 Test Street, Chennai",
                PaymentMethod = "Simulated"
            });

        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("order")
            .GetProperty("orderId")
            .GetInt32();
    }

    [Fact]
    public async Task Checkout_AnonymousUser_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/Orders/checkout",
            new { DeliveryAddress = "Test Address" });

        Assert.Equal(
            HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Checkout_ValidCart_ReturnsOrderAndReducesStock()
    {
        var userId = NewUserId();
        var productId = await SeedProductAsync(stock: 10);

        using var client = CreateCustomerClient(userId);

        await AddCartItemAsync(client, productId, 2);

        var response = await client.PostAsJsonAsync(
            "/api/Orders/checkout",
            new
            {
                DeliveryAddress = "123 Test Street, Chennai",
                PaymentMethod = "Simulated"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var order = body.GetProperty("order");

        Assert.Equal("Confirmed", order.GetProperty("orderStatus").GetString());
        Assert.Equal("Completed", order.GetProperty("paymentStatus").GetString());
        Assert.Equal(200, order.GetProperty("totalAmount").GetDecimal());
        Assert.Single(order.GetProperty("items").EnumerateArray());

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();

        var product = await db.Products
            .Include(p => p.Inventory)
            .FirstAsync(p => p.ProductId == productId);

        Assert.Equal(8, product.StockQuantity);
        Assert.Equal(8, product.Inventory.AvailableStock);

        var cart = await db.Carts
            .Include(c => c.Items)
            .FirstAsync(c => c.UserId == userId);

        Assert.Empty(cart.Items);
    }

    [Fact]
    public async Task Checkout_EmptyCart_ReturnsBadRequest()
    {
        using var client = CreateCustomerClient(NewUserId());

        var response = await client.PostAsJsonAsync(
            "/api/Orders/checkout",
            new
            {
                DeliveryAddress = "123 Test Street, Chennai",
                PaymentMethod = "Simulated"
            });

        Assert.Equal(
            HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetOrderHistory_AuthenticatedCustomer_ReturnsOrders()
    {
        var productId = await SeedProductAsync();
        using var client = CreateCustomerClient(NewUserId());

        await AddCartItemAsync(client, productId, 1);
        await CheckoutAndGetOrderIdAsync(client);

        var response = await client.GetAsync("/api/Orders");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var orders = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(orders.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task GetOrderById_OwnOrder_ReturnsOk()
    {
        var productId = await SeedProductAsync();
        using var client = CreateCustomerClient(NewUserId());

        await AddCartItemAsync(client, productId, 1);
        var orderId = await CheckoutAndGetOrderIdAsync(client);

        var response = await client.GetAsync(
            $"/api/Orders/{orderId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetOrderById_OtherCustomersOrder_ReturnsNotFound()
    {
        var productId = await SeedProductAsync();

        using var firstCustomer = CreateCustomerClient(NewUserId());
        using var secondCustomer = CreateCustomerClient(NewUserId());

        await AddCartItemAsync(firstCustomer, productId, 1);
        var orderId = await CheckoutAndGetOrderIdAsync(firstCustomer);

        var response = await secondCustomer.GetAsync(
            $"/api/Orders/{orderId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CancelOrder_ConfirmedOrder_RestoresStock()
    {
        var productId = await SeedProductAsync(stock: 10);
        using var client = CreateCustomerClient(NewUserId());

        await AddCartItemAsync(client, productId, 3);
        var orderId = await CheckoutAndGetOrderIdAsync(client);

        var response = await client.PutAsync(
            $"/api/Orders/{orderId}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();

        var product = await db.Products
            .Include(p => p.Inventory)
            .FirstAsync(p => p.ProductId == productId);

        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(10, product.Inventory.AvailableStock);

        var order = await db.Orders
            .Include(o => o.Payments)
            .FirstAsync(o => o.OrderId == orderId);

        Assert.Equal("Cancelled", order.OrderStatus);
        Assert.Equal("Refunded", order.Payments.First().PaymentStatus);
    }

    [Fact]
    public async Task CancelOrder_AlreadyCancelledOrder_DoesNotRestoreStockAgain()
    {
        var productId = await SeedProductAsync(stock: 10);
        using var client = CreateCustomerClient(NewUserId());

        await AddCartItemAsync(client, productId, 3);
        var orderId = await CheckoutAndGetOrderIdAsync(client);

        var firstResponse = await client.PutAsync(
            $"/api/Orders/{orderId}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var secondResponse = await client.PutAsync(
            $"/api/Orders/{orderId}/cancel", null);

        Assert.Equal(
            HttpStatusCode.BadRequest, secondResponse.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();

        var product = await db.Products
            .Include(p => p.Inventory)
            .FirstAsync(p => p.ProductId == productId);

        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(10, product.Inventory.AvailableStock);
    }
}
