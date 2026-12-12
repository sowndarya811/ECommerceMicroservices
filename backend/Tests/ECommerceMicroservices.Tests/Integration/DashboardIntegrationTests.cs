using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using ProductService.Api.Data;
using ProductService.Api.Entities;

namespace ECommerceMicroservices.Tests.Integration;

public class DashboardIntegrationTests : IClassFixture<ProductServiceFactory>
{
    private readonly ProductServiceFactory _factory;

    private const string JwtKey =
        "IntegrationTestSigningKey-2026-Product-Service";

    private const string JwtIssuer = "ProductIntegrationTests";
    private const string JwtAudience = "ProductIntegrationTests";

    public DashboardIntegrationTests(ProductServiceFactory factory)
    {
        _factory = factory;
    }

    private static string GenerateToken(string role)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "10001"),
            new Claim(ClaimTypes.Name, "Dashboard Test User"),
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

    private async Task SeedDashboardDataAsync()
    {
        using var scope = _factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ProductDbContext>();

        var category = new Category
        {
            CategoryName = $"Dashboard Category {Guid.NewGuid():N}",
            Description = "Dashboard integration test"
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync();

        var products = new[]
        {
            new Product
            {
                ProductName = $"Normal {Guid.NewGuid():N}",
                Price = 100,
                StockQuantity = 20,
                CategoryId = category.CategoryId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new Product
            {
                ProductName = $"LowStock {Guid.NewGuid():N}",
                Price = 100,
                StockQuantity = 3,
                CategoryId = category.CategoryId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            },
            new Product
            {
                ProductName = $"OutOfStock {Guid.NewGuid():N}",
                Price = 100,
                StockQuantity = 0,
                CategoryId = category.CategoryId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            }
        };

        db.Products.AddRange(products);
        await db.SaveChangesAsync();

        db.Inventories.AddRange(
            new Inventory
            {
                ProductId = products[0].ProductId,
                AvailableStock = 20,
                ReorderLevel = 5,
                LastUpdated = DateTime.UtcNow
            },
            new Inventory
            {
                ProductId = products[1].ProductId,
                AvailableStock = 3,
                ReorderLevel = 5,
                LastUpdated = DateTime.UtcNow
            },
            new Inventory
            {
                ProductId = products[2].ProductId,
                AvailableStock = 0,
                ReorderLevel = 5,
                LastUpdated = DateTime.UtcNow
            });

        await db.SaveChangesAsync();

        var order = new Order
        {
            UserId = 10001,
            OrderDate = DateTime.UtcNow,
            TotalAmount = 200,
            OrderStatus = "Confirmed",
            DeliveryAddress = "Dashboard Test Address"
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        db.OrderItems.Add(new OrderItem
        {
            OrderId = order.OrderId,
            ProductId = products[0].ProductId,
            Quantity = 2,
            UnitPrice = 100
        });

        db.Payments.Add(new Payment
        {
            OrderId = order.OrderId,
            PaymentMethod = "Simulated",
            Amount = 200,
            PaymentStatus = "Completed",
            PaymentDate = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task GetSummary_AnonymousUser_ReturnsUnauthorized()
    {
        using var client = CreateClient();

        var response = await client.GetAsync(
            "/api/Dashboard/summary");

        Assert.Equal(
            HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetSummary_Customer_ReturnsForbidden()
    {
        using var client = CreateClient("Customer");

        var response = await client.GetAsync(
            "/api/Dashboard/summary");

        Assert.Equal(
            HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetSummary_Admin_ReturnsDashboardData()
    {
        await SeedDashboardDataAsync();

        using var client = CreateClient("Admin");

        var response = await client.GetAsync(
            "/api/Dashboard/summary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(body.GetProperty("totalSales").GetDecimal() >= 200);
        Assert.True(body.GetProperty("totalOrders").GetInt32() >= 1);
        Assert.True(body.GetProperty("totalProducts").GetInt32() >= 3);
        Assert.Equal(5, body.GetProperty("totalCustomers").GetInt32());
        Assert.True(body.GetProperty("lowStockProducts").GetInt32() >= 1);
        Assert.True(body.GetProperty("outOfStockProducts").GetInt32() >= 1);

        var statuses = body.GetProperty("orderStatusSummary");

        Assert.Contains(
            statuses.EnumerateArray(),
            item => item.GetProperty("orderStatus").GetString() == "Confirmed");
    }
}

