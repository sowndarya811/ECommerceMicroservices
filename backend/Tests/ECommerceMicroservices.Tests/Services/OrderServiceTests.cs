
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ProductService.Api.Data;
using ProductService.Api.DTOs;
using ProductService.Api.Entities;
using ProductService.Api.Services;

namespace ECommerceMicroservices.Tests.Services;

public class OrderServiceTests
{
    private static ProductDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ProductDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w =>
                w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new ProductDbContext(options);
    }

    private static async Task<(Product Product, Cart Cart)> SeedCartAsync(
        ProductDbContext context,
        int userId = 1,
        int quantity = 2,
        decimal productPrice = 1000m,
        decimal cartPrice = 500m,
        int stock = 10,
        bool isActive = true)
    {
        var category = new Category
        {
            CategoryName = "Electronics"
        };

        var product = new Product
        {
            ProductName = "Laptop",
            Description = "Test laptop",
            Price = productPrice,
            StockQuantity = stock,
            IsActive = isActive,
            Category = category,
            CategoryId = 1
        };

        product.Inventory = new Inventory
        {
            AvailableStock = stock,
            ReorderLevel = 10,
            LastUpdated = DateTime.UtcNow,
            Product = product
        };

        context.Categories.Add(category);
        context.Products.Add(product);

        await context.SaveChangesAsync();

        var cart = new Cart
        {
            UserId = userId,
            Items = new List<CartItem>
            {
                new CartItem
                {
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = quantity,
                    UnitPrice = cartPrice
                }
            }
        };

        context.Carts.Add(cart);
        await context.SaveChangesAsync();

        return (product, cart);
    }

    private static CheckoutRequestDto ValidRequest() =>
        new()
        {
            DeliveryAddress = "12, Main Road, Chennai",
            PaymentMethod = "Simulated"
        };

    [Fact]
    public async Task CheckoutAsync_ValidCart_CreatesOrderAndPayment()
    {
        await using var context = CreateContext();
        var (product, cart) = await SeedCartAsync(context);
        var service = new OrderService(context);

        var result = await service.CheckoutAsync(1, ValidRequest());

        Assert.True(result.Success);
        Assert.NotNull(result.Order);
        Assert.Equal(2000m, result.Order.TotalAmount);
        Assert.Equal("Confirmed", result.Order.OrderStatus);
        Assert.Equal("Completed", result.Order.PaymentStatus);
        Assert.Single(result.Order.Items);
        Assert.Equal(2, result.Order.Items[0].Quantity);
        Assert.Equal(1000m, result.Order.Items[0].UnitPrice);
        Assert.Equal(2000m, result.Order.Items[0].Subtotal);

        Assert.Equal(8, product.StockQuantity);
        Assert.Equal(8, product.Inventory.AvailableStock);
        Assert.Empty(cart.Items);
        Assert.Single(await context.Orders.ToListAsync());
        Assert.Single(await context.Payments.ToListAsync());
    }

    [Fact]
    public async Task CheckoutAsync_EmptyCart_ReturnsFailure()
    {
        await using var context = CreateContext();
        context.Carts.Add(new Cart { UserId = 1 });
        await context.SaveChangesAsync();

        var service = new OrderService(context);

        var result = await service.CheckoutAsync(1, ValidRequest());

        Assert.False(result.Success);
        Assert.Equal("Your cart is empty.", result.Message);
        Assert.Null(result.Order);
        Assert.Empty(await context.Orders.ToListAsync());
    }

    [Fact]
    public async Task CheckoutAsync_InvalidQuantity_ReturnsFailure()
    {
        await using var context = CreateContext();
        await SeedCartAsync(context, quantity: 0);

        var service = new OrderService(context);

        var result = await service.CheckoutAsync(1, ValidRequest());

        Assert.False(result.Success);
        Assert.Equal("Invalid product quantity.", result.Message);
        Assert.Empty(await context.Orders.ToListAsync());
    }

    [Fact]
    public async Task CheckoutAsync_InsufficientStock_ReturnsFailure()
    {
        await using var context = CreateContext();
        var (product, _) = await SeedCartAsync(
            context, quantity: 5, stock: 2);

        var service = new OrderService(context);

        var result = await service.CheckoutAsync(1, ValidRequest());

        Assert.False(result.Success);
        Assert.Contains("Insufficient stock", result.Message);
        Assert.Equal(2, product.StockQuantity);
        Assert.Equal(2, product.Inventory.AvailableStock);
        Assert.Empty(await context.Orders.ToListAsync());
    }

    [Fact]
    public async Task CheckoutAsync_InactiveProduct_ReturnsFailure()
    {
        await using var context = CreateContext();
        await SeedCartAsync(context, isActive: false);

        var service = new OrderService(context);

        var result = await service.CheckoutAsync(1, ValidRequest());

        Assert.False(result.Success);
        Assert.Equal(
            "A product in your cart is unavailable.",
            result.Message);
        Assert.Empty(await context.Orders.ToListAsync());
    }

    [Fact]
    public async Task CheckoutAsync_EmptyAddress_ReturnsFailure()
    {
        await using var context = CreateContext();
        await SeedCartAsync(context);

        var service = new OrderService(context);
        var request = ValidRequest();
        request.DeliveryAddress = " ";

        var result = await service.CheckoutAsync(1, request);

        Assert.False(result.Success);
        Assert.Equal("Delivery address is required.", result.Message);
    }

    [Fact]
    public async Task CheckoutAsync_AddressExceedsLimit_ReturnsFailure()
    {
        await using var context = CreateContext();
        await SeedCartAsync(context);

        var service = new OrderService(context);
        var request = ValidRequest();
        request.DeliveryAddress = new string('A', 501);

        var result = await service.CheckoutAsync(1, request);

        Assert.False(result.Success);
        Assert.Equal(
            "Delivery address cannot exceed 500 characters.",
            result.Message);
    }

    [Fact]
    public async Task CheckoutAsync_EmptyPaymentMethod_ReturnsFailure()
    {
        await using var context = CreateContext();
        await SeedCartAsync(context);

        var service = new OrderService(context);
        var request = ValidRequest();
        request.PaymentMethod = "";

        var result = await service.CheckoutAsync(1, request);

        Assert.False(result.Success);
        Assert.Equal("Payment method is required.", result.Message);
    }

    [Fact]
    public async Task GetOrderHistoryAsync_ReturnsOnlyUsersOrders()
    {
        await using var context = CreateContext();
        var (product, _) = await SeedCartAsync(context);

        context.Orders.AddRange(
            new Order
            {
                UserId = 1,
                TotalAmount = 1000m,
                DeliveryAddress = "Chennai",
                OrderStatus = "Confirmed",
                Items = new List<OrderItem>
                {
                    new()
                    {
                        ProductId = product.ProductId,
                        Product = product,
                        Quantity = 1,
                        UnitPrice = 1000m
                    }
                },
                Payments = new List<Payment>
                {
                    new()
                    {
                        PaymentMethod = "Simulated",
                        Amount = 1000m,
                        PaymentStatus = "Completed"
                    }
                }
            },
            new Order
            {
                UserId = 2,
                TotalAmount = 2000m,
                DeliveryAddress = "Madurai",
                OrderStatus = "Confirmed"
            });

        await context.SaveChangesAsync();

        var service = new OrderService(context);

        var result = await service.GetOrderHistoryAsync(1);

        Assert.Single(result);
        Assert.All(result, order => Assert.Equal(1, order.UserId));
    }

    [Fact]
    public async Task GetOrderByIdAsync_OwnOrder_ReturnsOrder()
    {
        await using var context = CreateContext();
        var (product, _) = await SeedCartAsync(context);

        var order = new Order
        {
            UserId = 1,
            TotalAmount = 1000m,
            DeliveryAddress = "Chennai",
            OrderStatus = "Confirmed",
            Items = new List<OrderItem>
            {
                new()
                {
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = 1,
                    UnitPrice = 1000m
                }
            }
        };

        context.Orders.Add(order);
        await context.SaveChangesAsync();

        var service = new OrderService(context);

        var result = await service.GetOrderByIdAsync(1, order.OrderId);

        Assert.NotNull(result);
        Assert.Equal(order.OrderId, result.OrderId);
    }

    [Fact]
    public async Task GetOrderByIdAsync_OtherUsersOrder_ReturnsNull()
    {
        await using var context = CreateContext();
        var (product, _) = await SeedCartAsync(context);

        var order = new Order
        {
            UserId = 2,
            TotalAmount = 1000m,
            DeliveryAddress = "Madurai",
            OrderStatus = "Confirmed",
            Items = new List<OrderItem>
            {
                new()
                {
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = 1,
                    UnitPrice = 1000m
                }
            }
        };

        context.Orders.Add(order);
        await context.SaveChangesAsync();

        var service = new OrderService(context);

        var result = await service.GetOrderByIdAsync(1, order.OrderId);

        Assert.Null(result);
    }

    [Fact]
    public async Task CancelOrderAsync_ConfirmedOrder_RestocksAndRefunds()
    {
        await using var context = CreateContext();
        var (product, _) = await SeedCartAsync(context);
        var service = new OrderService(context);

        var checkout = await service.CheckoutAsync(1, ValidRequest());

        Assert.True(checkout.Success);
        Assert.Equal(8, product.StockQuantity);
        Assert.Equal(8, product.Inventory.AvailableStock);

        var result = await service.CancelOrderAsync(
            1, checkout.Order!.OrderId);

        Assert.True(result.Success);
        Assert.Equal(
            "Order cancelled successfully. Simulated refund completed.",
            result.Message);

        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(10, product.Inventory.AvailableStock);

        var savedOrder = await context.Orders
            .Include(o => o.Payments)
            .FirstAsync();

        Assert.Equal("Cancelled", savedOrder.OrderStatus);
        Assert.Equal("Refunded", savedOrder.Payments.First().PaymentStatus);
    }

    [Fact]
    public async Task CancelOrderAsync_OtherUsersOrder_ReturnsNotFound()
    {
        await using var context = CreateContext();
        await SeedCartAsync(context);
        var service = new OrderService(context);

        var checkout = await service.CheckoutAsync(1, ValidRequest());

        Assert.True(checkout.Success);
        Assert.NotNull(checkout.Order);

        var result = await service.CancelOrderAsync(
            2, checkout.Order!.OrderId);

        Assert.False(result.Success);
        Assert.Equal("Order not found.", result.Message);
    }


    [Fact]
    public async Task CancelOrderAsync_AlreadyCancelledOrder_ReturnsFailure()
    {
        await using var context = CreateContext();
        var (product, _) = await SeedCartAsync(context);
        var service = new OrderService(context);

        var checkout = await service.CheckoutAsync(1, ValidRequest());

        Assert.True(checkout.Success);
        Assert.NotNull(checkout.Order);

        var orderId = checkout.Order!.OrderId;

        var firstResult = await service.CancelOrderAsync(1, orderId);

        Assert.True(firstResult.Success);
        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(10, product.Inventory.AvailableStock);

        var secondResult = await service.CancelOrderAsync(1, orderId);

        Assert.False(secondResult.Success);
        Assert.Equal(
            "This order cannot be cancelled.",
            secondResult.Message);

        // Stock must not be restored again.
        Assert.Equal(10, product.StockQuantity);
        Assert.Equal(10, product.Inventory.AvailableStock);

        // Payment must remain refunded.
        var savedOrder = await context.Orders
            .Include(o => o.Payments)
            .FirstAsync();

        Assert.Equal("Cancelled", savedOrder.OrderStatus);
        Assert.Equal("Refunded", savedOrder.Payments.First().PaymentStatus);
    }
}
