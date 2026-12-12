
using System.Data;
using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;
using ProductService.Api.DTOs;
using ProductService.Api.Entities;

namespace ProductService.Api.Services;

public interface IOrderService
{
    Task<(bool Success, string Message, OrderResponseDto? Order)>
        CheckoutAsync(int userId, CheckoutRequestDto request);

    Task<List<OrderResponseDto>> GetOrderHistoryAsync(int userId);

    Task<OrderResponseDto?> GetOrderByIdAsync(int userId, int orderId);

    Task<(bool Success, string Message)> CancelOrderAsync(int userId, int orderId);
}

public class OrderService : IOrderService
{
    private readonly ProductDbContext _context;

    public OrderService(ProductDbContext context)
    {
        _context = context;
    }

    public async Task<(bool Success, string Message, OrderResponseDto? Order)>
        CheckoutAsync(int userId, CheckoutRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.DeliveryAddress))
            return (false, "Delivery address is required.", null);

        if (request.DeliveryAddress.Length > 500)
            return (false, "Delivery address cannot exceed 500 characters.", null);

        if (string.IsNullOrWhiteSpace(request.PaymentMethod))
            return (false, "Payment method is required.", null);

        await using var transaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var cart = await _context.Carts
                .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Inventory)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null || !cart.Items.Any())
                return (false, "Your cart is empty.", null);

            foreach (var item in cart.Items)
            {
                if (item.Quantity <= 0)
                    return (false, "Invalid product quantity.", null);

                if (item.Product == null || !item.Product.IsActive)
                    return (false, "A product in your cart is unavailable.", null);

                var inventory = item.Product.Inventory;

                if (inventory == null)
                    return (false,
                        $"Inventory record not found for {item.Product.ProductName}.", null);

                if (inventory.AvailableStock < item.Quantity ||
                    item.Product.StockQuantity < item.Quantity)
                {
                    return (false,
                        $"Insufficient stock for {item.Product.ProductName}.", null);
                }
            }

            var order = new Order
            {
                UserId = userId,
                OrderDate = DateTime.UtcNow,
                OrderStatus = "Confirmed",
                DeliveryAddress = request.DeliveryAddress.Trim()
            };

            foreach (var item in cart.Items)
            {
                var product = item.Product;
                var inventory = product.Inventory;

                order.Items.Add(new OrderItem
                {
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = item.Quantity,
                    UnitPrice = product.Price
                });

                order.TotalAmount += product.Price * item.Quantity;

                product.StockQuantity -= item.Quantity;
                inventory.AvailableStock -= item.Quantity;
                inventory.LastUpdated = DateTime.UtcNow;
            }

            order.Payments.Add(new Payment
            {
                PaymentMethod = request.PaymentMethod.Trim(),
                Amount = order.TotalAmount,
                PaymentStatus = "Completed",
                PaymentDate = DateTime.UtcNow
            });

            _context.Orders.Add(order);

            cart.Items.Clear();
            cart.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, "Order placed and simulated payment completed.",
                ToDto(order));
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<OrderResponseDto>> GetOrderHistoryAsync(int userId)
    {
        var orders = await _context.Orders
            .Where(o => o.UserId == userId)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .Include(o => o.Payments)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        return orders.Select(ToDto).ToList();
    }

    public async Task<OrderResponseDto?> GetOrderByIdAsync(
        int userId, int orderId)
    {
        var order = await _context.Orders
            .Where(o => o.OrderId == orderId && o.UserId == userId)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
            .Include(o => o.Payments)
            .FirstOrDefaultAsync();

        return order == null ? null : ToDto(order);
    }

    public async Task<(bool Success, string Message)> CancelOrderAsync(
        int userId, int orderId)
    {
        await using var transaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable);

        try
        {
            var order = await _context.Orders
                .Where(o => o.OrderId == orderId && o.UserId == userId)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p.Inventory)
                .Include(o => o.Payments)
                .FirstOrDefaultAsync();

            if (order == null)
                return (false, "Order not found.");

            if (order.OrderStatus != "Confirmed")
                return (false, "This order cannot be cancelled.");

            foreach (var item in order.Items)
            {
                if (item.Product.Inventory == null)
                {
                    return (false,
                        $"Inventory record not found for {item.Product.ProductName}.");
                }
            }

            foreach (var item in order.Items)
            {
                var product = item.Product;
                var inventory = product.Inventory;

                product.StockQuantity += item.Quantity;
                inventory.AvailableStock += item.Quantity;
                inventory.LastUpdated = DateTime.UtcNow;
            }

            order.OrderStatus = "Cancelled";

            var payment = order.Payments
                .FirstOrDefault(p => p.PaymentStatus == "Completed");

            if (payment != null)
                payment.PaymentStatus = "Refunded";

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true,
                "Order cancelled successfully. Simulated refund completed.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static OrderResponseDto ToDto(Order order)
    {
        return new OrderResponseDto
        {
            OrderId = order.OrderId,
            UserId = order.UserId,
            OrderDate = order.OrderDate,
            TotalAmount = order.TotalAmount,
            OrderStatus = order.OrderStatus,
            DeliveryAddress = order.DeliveryAddress,
            PaymentStatus = order.Payments
                .FirstOrDefault()?.PaymentStatus ?? "Pending",
            Items = order.Items.Select(item => new OrderItemResponseDto
            {
                OrderItemId = item.OrderItemId,
                ProductId = item.ProductId,
                ProductName = item.Product.ProductName,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                Subtotal = item.UnitPrice * item.Quantity
            }).ToList()
        };
    }
}
