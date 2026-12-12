namespace ProductService.Api.DTOs;

public class DashboardSummaryDto
{
    public decimal TotalSales { get; set; }

    public int TotalOrders { get; set; }

    public int TotalProducts { get; set; }

    public int TotalCustomers { get; set; }

    public int LowStockProducts { get; set; }

    public int OutOfStockProducts { get; set; }

    public List<OrderStatusSummaryDto> OrderStatusSummary { get; set; }
        = new();
}

public class OrderStatusSummaryDto
{
    public string OrderStatus { get; set; } = string.Empty;

    public int Count { get; set; }
}