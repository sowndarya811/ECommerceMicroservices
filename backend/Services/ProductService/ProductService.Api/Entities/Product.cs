
namespace ProductService.Api.Entities;

public class Product
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Price { get; set; }
    public int StockQuantity { get; set; } = 100;

    public int CategoryId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    // Navigation property
    public Category Category { get; set; } = null!;
public Inventory Inventory { get; set; } = null!;
}
