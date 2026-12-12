
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProductService.Api.Controllers;
using ProductService.Api.DTOs;
using ProductService.Api.Services;

namespace ECommerceMicroservices.Tests.Controllers;

public class DashboardControllerTests
{
    private readonly Mock<IDashboardService> _dashboardService = new();

    [Fact]
    public async Task GetSummary_ReturnsOkWithDashboardSummary()
    {
        // Arrange
        var summary = new DashboardSummaryDto
        {
            TotalSales = 5000m,
            TotalOrders = 10,
            TotalProducts = 20,
            TotalCustomers = 15,
            LowStockProducts = 3,
            OutOfStockProducts = 2,
            OrderStatusSummary = new List<OrderStatusSummaryDto>
            {
                new() { OrderStatus = "Confirmed", Count = 5 },
                new() { OrderStatus = "Pending", Count = 3 },
                new() { OrderStatus = "Cancelled", Count = 2 }
            }
        };

        _dashboardService
            .Setup(x => x.GetSummaryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(summary);

        var controller = new DashboardController(_dashboardService.Object);

        // Act
        var result = await controller.GetSummary(CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnedSummary = Assert.IsType<DashboardSummaryDto>(okResult.Value);

        Assert.Equal(5000m, returnedSummary.TotalSales);
        Assert.Equal(10, returnedSummary.TotalOrders);
        Assert.Equal(20, returnedSummary.TotalProducts);
        Assert.Equal(15, returnedSummary.TotalCustomers);
        Assert.Equal(3, returnedSummary.LowStockProducts);
        Assert.Equal(2, returnedSummary.OutOfStockProducts);
        Assert.Equal(3, returnedSummary.OrderStatusSummary.Count);

        _dashboardService.Verify(
            x => x.GetSummaryAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetSummary_WhenNoData_ReturnsOkWithEmptySummary()
    {
        // Arrange
        var summary = new DashboardSummaryDto();

        _dashboardService
            .Setup(x => x.GetSummaryAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(summary);

        var controller = new DashboardController(_dashboardService.Object);

        // Act
        var result = await controller.GetSummary(CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnedSummary = Assert.IsType<DashboardSummaryDto>(okResult.Value);

        Assert.Equal(0m, returnedSummary.TotalSales);
        Assert.Equal(0, returnedSummary.TotalOrders);
        Assert.Equal(0, returnedSummary.TotalProducts);
        Assert.Equal(0, returnedSummary.TotalCustomers);
        Assert.Empty(returnedSummary.OrderStatusSummary);
    }

    [Fact]
    public async Task GetSummary_PassesCancellationTokenToService()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();
        var token = cancellationTokenSource.Token;

        _dashboardService
            .Setup(x => x.GetSummaryAsync(token))
            .ReturnsAsync(new DashboardSummaryDto());

        var controller = new DashboardController(_dashboardService.Object);

        // Act
        await controller.GetSummary(token);

        // Assert
        _dashboardService.Verify(
            x => x.GetSummaryAsync(token),
            Times.Once);
    }
}
