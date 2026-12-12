namespace ProductService.Api.DTOs;

public class InventoryResponseDto
{
    public int InventoryId { get; set; }

    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public int AvailableStock { get; set; }

    public int ReorderLevel { get; set; }

    public DateTime LastUpdated { get; set; }
}

public class StockAdjustmentDto
{
    public int Quantity { get; set; }

    public string AdjustmentType { get; set; } = string.Empty;
}