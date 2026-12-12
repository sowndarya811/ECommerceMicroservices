
using Microsoft.EntityFrameworkCore;
using Moq;
using ProductService.Api.Data;
using ProductService.Api.Entities;
using ProductService.Api.Services;

namespace ECommerceMicroservices.Tests.Services;

public class DashboardServiceTests
{
    private readonly Mock<IIdentityServiceClient> _identityService = new();

    private static ProductDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ProductDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ProductDbContext(options);
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsDashboardMetrics()
    {
        await using var context = CreateContext();

        // Arrange
        context.Products.AddRange(
            new Product { ProductId = 1, ProductName = "Laptop", IsActive = true },
            new Product { ProductId = 2, ProductName = "Mouse", IsActive = true },
            new Product { ProductId = 3, ProductName = "Keyboard", IsActive = true },
            new Product { ProductId = 4, ProductName = "Inactive", IsActive = false }
        );

        context.Inventories.AddRange(
            new Inventory { ProductId = 1, AvailableStock = 5, ReorderLevel = 10 },
            new Inventory { ProductId = 2, AvailableStock = 0, ReorderLevel = 5 },
            new Inventory { ProductId = 3, AvailableStock = 20, ReorderLevel = 5 }
        );

        context.Orders.AddRange(
            new Order { OrderId = 1, OrderStatus = "Confirmed", TotalAmount = 500 },
            new Order { OrderId = 2, OrderStatus = "Pending", TotalAmount = 300 },
            new Order { OrderId = 3, OrderStatus = "Cancelled", TotalAmount = 200 }
        );

        context.Payments.AddRange(
            new Payment { OrderId = 1, Amount = 500, PaymentStatus = "Completed" },
            new Payment { OrderId = 2, Amount = 300, PaymentStatus = "Pending" },
            new Payment { OrderId = 3, Amount = 200, PaymentStatus = "Refunded" }
        );

        await context.SaveChangesAsync();

        _identityService
            .Setup(x => x.GetCustomerCountAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(7);

        var service = new DashboardService(context, _identityService.Object);

        // Act
        var result = await service.GetSummaryAsync();

        // Assert
        Assert.Equal(500m, result.TotalSales);
        Assert.Equal(3, result.TotalOrders);
        Assert.Equal(3, result.TotalProducts);
        Assert.Equal(7, result.TotalCustomers);
        Assert.Equal(1, result.LowStockProducts);
        Assert.Equal(1, result.OutOfStockProducts);

        Assert.Equal(3, result.OrderStatusSummary.Sum(x => x.Count));
        Assert.Contains(result.OrderStatusSummary,
            x => x.OrderStatus == "Confirmed" && x.Count == 1);
        Assert.Contains(result.OrderStatusSummary,
            x => x.OrderStatus == "Pending" && x.Count == 1);
        Assert.Contains(result.OrderStatusSummary,
            x => x.OrderStatus == "Cancelled" && x.Count == 1);
    }

    [Fact]
    public async Task GetSummaryAsync_WhenDatabaseIsEmpty_ReturnsZeroMetrics()
    {
        await using var context = CreateContext();

        _identityService
            .Setup(x => x.GetCustomerCountAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var service = new DashboardService(context, _identityService.Object);

        // Act
        var result = await service.GetSummaryAsync();

        // Assert
        Assert.Equal(0m, result.TotalSales);
        Assert.Equal(0, result.TotalOrders);
        Assert.Equal(0, result.TotalProducts);
        Assert.Equal(0, result.TotalCustomers);
        Assert.Equal(0, result.LowStockProducts);
        Assert.Equal(0, result.OutOfStockProducts);
        Assert.Empty(result.OrderStatusSummary);
    }
}
