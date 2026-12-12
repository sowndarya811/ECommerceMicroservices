using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;
using ProductService.Api.DTOs;

namespace ProductService.Api.Services;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(
        CancellationToken cancellationToken = default);
}

public class DashboardService : IDashboardService
{
    private readonly ProductDbContext _context;
    private readonly IIdentityServiceClient _identityService;

    public DashboardService(
        ProductDbContext context,
        IIdentityServiceClient identityService)
    {
        _context = context;
        _identityService = identityService;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        // Total sales from completed payments only.
        // Cancelled orders have their payments marked as Refunded.
        var totalSales = await _context.Payments
            .AsNoTracking()
            .Where(p => p.PaymentStatus == "Completed")
            .SumAsync(p => (decimal?)p.Amount, cancellationToken)
            ?? 0m;

        // Total orders
        var totalOrders = await _context.Orders
            .AsNoTracking()
            .CountAsync(cancellationToken);

        // Total active products
        var totalProducts = await _context.Products
            .AsNoTracking()
            .CountAsync(p => p.IsActive, cancellationToken);

        // Low-stock products
        var lowStockProducts = await _context.Inventories
            .AsNoTracking()
            .CountAsync(i =>
                i.Product.IsActive &&
                i.AvailableStock > 0 &&
                i.AvailableStock <= i.ReorderLevel,
                cancellationToken);

        // Out-of-stock products
        var outOfStockProducts = await _context.Inventories
            .AsNoTracking()
            .CountAsync(i =>
                i.Product.IsActive &&
                i.AvailableStock == 0,
                cancellationToken);

        // Order status summary
        var orderStatusSummary = await _context.Orders
            .AsNoTracking()
            .GroupBy(o => o.OrderStatus)
            .Select(group => new OrderStatusSummaryDto
            {
                OrderStatus = group.Key,
                Count = group.Count()
            })
            .OrderBy(summary => summary.OrderStatus)
            .ToListAsync(cancellationToken);

        // Total active customers from Identity Service
        var totalCustomers =
            await _identityService.GetCustomerCountAsync(
                cancellationToken);

        return new DashboardSummaryDto
        {
            TotalSales = totalSales,
            TotalOrders = totalOrders,
            TotalProducts = totalProducts,
            TotalCustomers = totalCustomers,
            LowStockProducts = lowStockProducts,
            OutOfStockProducts = outOfStockProducts,
            OrderStatusSummary = orderStatusSummary
        };
    }
}