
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

        product.Inventory = new Inventory
        {
            AvailableStock = 10,
            ReorderLevel = 5,
            LastUpdated = DateTime.UtcNow,
            Product = product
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

        // Force payment insertion to fail.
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

        // Checkout should throw when payment insertion fails.
        await Assert.ThrowsAsync<DbUpdateException>(
            () => service.CheckoutAsync(1, request));

        // Reload product from database.
        await context.Entry(product).ReloadAsync();

        // Verify product stock was rolled back.
        Assert.Equal(10, product.StockQuantity);

        // Verify inventory stock was also rolled back.
        var savedInventory = await context.Inventories
            .AsNoTracking()
            .SingleAsync(i => i.ProductId == product.ProductId);

        Assert.Equal(10, savedInventory.AvailableStock);

        // Verify no order was persisted.
        Assert.Equal(
            0,
            await context.Orders.AsNoTracking().CountAsync());

        // Verify no payment was persisted.
        Assert.Equal(
            0,
            await context.Payments.AsNoTracking().CountAsync());

        // Verify cart item remains available.
        Assert.Equal(
            1,
            await context.CartItems.AsNoTracking().CountAsync());
    }
}
