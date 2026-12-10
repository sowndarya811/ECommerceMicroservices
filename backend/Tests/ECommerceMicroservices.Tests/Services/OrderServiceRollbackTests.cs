
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;
using ProductService.Api.DTOs;
using ProductService.Api.Entities;
using ProductService.Api.Services;

namespace ECommerceMicroservices.Tests.Services;

public class OrderServiceRollbackTests
{
    [Fact]
    public async Task CheckoutAsync_PaymentFails_RollsBackEntireTransaction()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");

        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ProductDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ProductDbContext(options);

        await context.Database.EnsureCreatedAsync();

        var category = new Category
        {
            CategoryName = "Electronics"
        };

        var product = new Product
        {
            ProductName = "Laptop",
            Description = "Test laptop",
            Price = 1000m,
            StockQuantity = 10,
            IsActive = true,
            Category = category
        };

        context.Products.Add(product);

        var cart = new Cart
        {
            UserId = 1
        };

        context.Carts.Add(cart);

        await context.SaveChangesAsync();

        context.CartItems.Add(new CartItem
        {
            CartId = cart.CartId,
            ProductId = product.ProductId,
            Quantity = 2,
            UnitPrice = 1000m
        });

        await context.SaveChangesAsync();

        // Force payment insertion to fail after checkout starts.
        await context.Database.ExecuteSqlRawAsync(
            """
            CREATE TRIGGER FailPaymentInsert
            BEFORE INSERT ON Payments
            BEGIN
                SELECT RAISE(ABORT, 'Simulated payment failure');
            END;
            """);

        var service = new OrderService(context);

        var request = new CheckoutRequestDto
        {
            DeliveryAddress = "12, Main Road, Chennai",
            PaymentMethod = "Simulated"
        };

        // Checkout should fail when payment insertion is attempted.
        await Assert.ThrowsAsync<DbUpdateException>(
            () => service.CheckoutAsync(1, request));

        // Reload tracked product to verify database value.
        await context.Entry(product).ReloadAsync();

        Assert.Equal(10, product.StockQuantity);

        // Verify that no order or payment was persisted.
        Assert.Equal(
            0,
            await context.Orders.AsNoTracking().CountAsync());

        Assert.Equal(
            0,
            await context.Payments.AsNoTracking().CountAsync());

        // Cart item must remain available after rollback.
        Assert.Equal(
            1,
            await context.CartItems.AsNoTracking().CountAsync());
    }
}
