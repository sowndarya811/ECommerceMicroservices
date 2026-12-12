
using ProductService.Api.DTOs;
using ProductService.Api.Entities;
using ProductService.Api.Repositories;

namespace ProductService.Api.Services;

public interface ICartService
{
    Task<CartResponseDto> GetCartAsync(int userId);

    Task<(bool Success, string Message, CartResponseDto? Cart)>
        AddToCartAsync(int userId, int productId, int quantity);

    Task<(bool Success, string Message, CartResponseDto? Cart)>
        UpdateQuantityAsync(int userId, int cartItemId, int quantity);

    Task<(bool Success, string Message, CartResponseDto? Cart)>
        RemoveItemAsync(int userId, int cartItemId);
}

public class CartService : ICartService
{
    private readonly ICartRepository _repository;

    public CartService(ICartRepository repository)
    {
        _repository = repository;
    }

    public async Task<CartResponseDto> GetCartAsync(int userId)
    {
        var cart = await _repository.GetCartByUserIdAsync(userId);

        return cart == null
            ? new CartResponseDto { UserId = userId }
            : ToDto(cart);
    }

    public async Task<(bool Success, string Message, CartResponseDto? Cart)>
        AddToCartAsync(int userId, int productId, int quantity)
    {
        if (quantity <= 0)
            return (false, "Quantity must be greater than zero.", null);

        var product = await _repository.GetProductByIdAsync(productId);

        if (product == null)
            return (false, "Product not found or unavailable.", null);

        if (product.Inventory == null)
            return (false, "Inventory record not found for this product.", null);

        var availableStock = Math.Min(
            product.StockQuantity,
            product.Inventory.AvailableStock);

        if (availableStock <= 0)
            return (false, "Product is out of stock.", null);

        if (quantity > availableStock)
            return (false, "Requested quantity exceeds available stock.", null);

        var cart = await _repository.GetCartByUserIdAsync(userId);

        if (cart == null)
        {
            cart = new Cart { UserId = userId };
            await _repository.AddCartAsync(cart);
        }

        var existingItem = cart.Items.FirstOrDefault(
            i => i.ProductId == productId);

        if (existingItem != null)
        {
            if (existingItem.Quantity + quantity > availableStock)
                return (false, "Requested quantity exceeds available stock.", null);

            existingItem.Quantity += quantity;
            existingItem.UnitPrice = product.Price;
        }
        else
        {
            cart.Items.Add(new CartItem
            {
                ProductId = productId,
                Product = product,
                Quantity = quantity,
                UnitPrice = product.Price
            });
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _repository.SaveAsync();

        return (true, "Product added to cart successfully.", ToDto(cart));
    }

    public async Task<(bool Success, string Message, CartResponseDto? Cart)>
        UpdateQuantityAsync(int userId, int cartItemId, int quantity)
    {
        if (quantity <= 0)
            return (false, "Quantity must be greater than zero.", null);

        var cart = await _repository.GetCartByUserIdAsync(userId);

        if (cart == null)
            return (false, "Cart not found.", null);

        var item = cart.Items.FirstOrDefault(
            i => i.CartItemId == cartItemId);

        if (item == null)
            return (false, "Cart item not found.", null);

        if (item.Product == null || !item.Product.IsActive)
            return (false, "Product is unavailable.", null);

        if (item.Product.Inventory == null)
            return (false, "Inventory record not found for this product.", null);

        var availableStock = Math.Min(
            item.Product.StockQuantity,
            item.Product.Inventory.AvailableStock);

        if (quantity > availableStock)
            return (false, "Requested quantity exceeds available stock.", null);

        item.Quantity = quantity;
        item.UnitPrice = item.Product.Price;
        cart.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveAsync();

        return (true, "Cart quantity updated successfully.", ToDto(cart));
    }

    public async Task<(bool Success, string Message, CartResponseDto? Cart)>
        RemoveItemAsync(int userId, int cartItemId)
    {
        var cart = await _repository.GetCartByUserIdAsync(userId);

        if (cart == null)
            return (false, "Cart not found.", null);

        var item = cart.Items.FirstOrDefault(
            i => i.CartItemId == cartItemId);

        if (item == null)
            return (false, "Cart item not found.", null);

        cart.Items.Remove(item);
        cart.UpdatedAt = DateTime.UtcNow;

        await _repository.SaveAsync();

        return (true, "Item removed from cart successfully.", ToDto(cart));
    }

    private static CartResponseDto ToDto(Cart cart)
    {
        var items = cart.Items.Select(item =>
            new CartItemResponseDto
            {
                CartItemId = item.CartItemId,
                ProductId = item.ProductId,
                ProductName = item.Product.ProductName,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity,
                Subtotal = item.UnitPrice * item.Quantity,
                StockQuantity = item.Product.Inventory?.AvailableStock ?? 0
            }).ToList();

        return new CartResponseDto
        {
            CartId = cart.CartId,
            UserId = cart.UserId,
            Items = items,
            TotalAmount = items.Sum(i => i.Subtotal)
        };
    }
}
