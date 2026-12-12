
using Moq;
using ProductService.Api.Entities;
using ProductService.Api.Repositories;
using ProductService.Api.Services;

namespace ECommerceMicroservices.Tests.Services;

public class CartServiceTests
{
    private readonly Mock<ICartRepository> _repository = new();

    private CartService CreateService() => new(_repository.Object);

    private static Product CreateProduct(
        int id = 1,
        string name = "Laptop",
        decimal price = 50000,
        int stock = 10,
        bool active = true)
    {
        var product = new Product
        {
            ProductId = id,
            ProductName = name,
            Price = price,
            StockQuantity = stock,
            IsActive = active
        };

        product.Inventory = new Inventory
        {
            InventoryId = id,
            ProductId = id,
            AvailableStock = stock,
            ReorderLevel = 10,
            LastUpdated = DateTime.UtcNow,
            Product = product
        };

        return product;
    }

    private static Cart CreateCart()
    {
        var product = CreateProduct();

        return new Cart
        {
            CartId = 1,
            UserId = 101,
            Items = new List<CartItem>
            {
                new()
                {
                    CartItemId = 1,
                    CartId = 1,
                    ProductId = product.ProductId,
                    Product = product,
                    Quantity = 2,
                    UnitPrice = 50000
                }
            }
        };
    }

    [Fact]
    public async Task GetCartAsync_ExistingCart_ReturnsCartWithTotal()
    {
        var cart = CreateCart();

        _repository.Setup(r => r.GetCartByUserIdAsync(101))
            .ReturnsAsync(cart);

        var result = await CreateService().GetCartAsync(101);

        Assert.Equal(101, result.UserId);
        Assert.Single(result.Items);
        Assert.Equal(100000, result.TotalAmount);
    }

    [Fact]
    public async Task GetCartAsync_NoCart_ReturnsEmptyCart()
    {
        _repository.Setup(r => r.GetCartByUserIdAsync(101))
            .ReturnsAsync((Cart?)null);

        var result = await CreateService().GetCartAsync(101);

        Assert.Equal(101, result.UserId);
        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalAmount);
    }

    [Fact]
    public async Task AddToCartAsync_ValidProduct_ReturnsSuccess()
    {
        var product = CreateProduct();

        _repository.Setup(r => r.GetProductByIdAsync(1))
            .ReturnsAsync(product);

        _repository.Setup(r => r.GetCartByUserIdAsync(101))
            .ReturnsAsync((Cart?)null);

        var result = await CreateService().AddToCartAsync(101, 1, 2);

        Assert.True(result.Success);
        Assert.Equal("Product added to cart successfully.", result.Message);
        Assert.NotNull(result.Cart);
        Assert.Single(result.Cart.Items);
        Assert.Equal(2, result.Cart.Items[0].Quantity);
        Assert.Equal(100000, result.Cart.TotalAmount);

        _repository.Verify(r => r.AddCartAsync(It.IsAny<Cart>()), Times.Once);
        _repository.Verify(r => r.SaveAsync(), Times.Once);
    }

    [Fact]
    public async Task AddToCartAsync_InvalidQuantity_ReturnsFailure()
    {
        var result = await CreateService().AddToCartAsync(101, 1, 0);

        Assert.False(result.Success);
        Assert.Equal("Quantity must be greater than zero.", result.Message);
        _repository.Verify(r => r.SaveAsync(), Times.Never);
    }

    [Fact]
    public async Task AddToCartAsync_ProductNotFound_ReturnsFailure()
    {
        _repository.Setup(r => r.GetProductByIdAsync(99))
            .ReturnsAsync((Product?)null);

        var result = await CreateService().AddToCartAsync(101, 99, 1);

        Assert.False(result.Success);
        Assert.Equal("Product not found or unavailable.", result.Message);
    }

    [Fact]
    public async Task AddToCartAsync_OutOfStock_ReturnsFailure()
    {
        var product = CreateProduct(stock: 0);

        _repository.Setup(r => r.GetProductByIdAsync(1))
            .ReturnsAsync(product);

        var result = await CreateService().AddToCartAsync(101, 1, 1);

        Assert.False(result.Success);
        Assert.Equal("Product is out of stock.", result.Message);
    }

    [Fact]
    public async Task AddToCartAsync_QuantityExceedsStock_ReturnsFailure()
    {
        var product = CreateProduct(stock: 5);

        _repository.Setup(r => r.GetProductByIdAsync(1))
            .ReturnsAsync(product);

        var result = await CreateService().AddToCartAsync(101, 1, 6);

        Assert.False(result.Success);
        Assert.Equal("Requested quantity exceeds available stock.", result.Message);
    }

    [Fact]
    public async Task AddToCartAsync_ExistingItem_IncreasesQuantity()
    {
        var cart = CreateCart();
        var product = cart.Items.First().Product;

        _repository.Setup(r => r.GetProductByIdAsync(1))
            .ReturnsAsync(product);

        _repository.Setup(r => r.GetCartByUserIdAsync(101))
            .ReturnsAsync(cart);

        var result = await CreateService().AddToCartAsync(101, 1, 2);

        Assert.True(result.Success);
        Assert.Equal(4, result.Cart!.Items[0].Quantity);
        Assert.Equal(200000, result.Cart.TotalAmount);
    }

    [Fact]
    public async Task UpdateQuantityAsync_ValidQuantity_ReturnsSuccess()
    {
        var cart = CreateCart();

        _repository.Setup(r => r.GetCartByUserIdAsync(101))
            .ReturnsAsync(cart);

        var result = await CreateService()
            .UpdateQuantityAsync(101, 1, 3);

        Assert.True(result.Success);
        Assert.Equal(3, result.Cart!.Items[0].Quantity);
        Assert.Equal(150000, result.Cart.TotalAmount);
        _repository.Verify(r => r.SaveAsync(), Times.Once);
    }

    [Fact]
    public async Task UpdateQuantityAsync_InvalidQuantity_ReturnsFailure()
    {
        var result = await CreateService()
            .UpdateQuantityAsync(101, 1, 0);

        Assert.False(result.Success);
        Assert.Equal("Quantity must be greater than zero.", result.Message);
    }

    [Fact]
    public async Task UpdateQuantityAsync_QuantityExceedsStock_ReturnsFailure()
    {
        var cart = CreateCart();

        _repository.Setup(r => r.GetCartByUserIdAsync(101))
            .ReturnsAsync(cart);

        var result = await CreateService()
            .UpdateQuantityAsync(101, 1, 11);

        Assert.False(result.Success);
        Assert.Equal("Requested quantity exceeds available stock.", result.Message);
    }

    [Fact]
    public async Task UpdateQuantityAsync_CartNotFound_ReturnsFailure()
    {
        _repository.Setup(r => r.GetCartByUserIdAsync(101))
            .ReturnsAsync((Cart?)null);

        var result = await CreateService()
            .UpdateQuantityAsync(101, 1, 2);

        Assert.False(result.Success);
        Assert.Equal("Cart not found.", result.Message);
    }

    [Fact]
    public async Task UpdateQuantityAsync_ItemNotFound_ReturnsFailure()
    {
        var cart = CreateCart();

        _repository.Setup(r => r.GetCartByUserIdAsync(101))
            .ReturnsAsync(cart);

        var result = await CreateService()
            .UpdateQuantityAsync(101, 999, 2);

        Assert.False(result.Success);
        Assert.Equal("Cart item not found.", result.Message);
    }

    [Fact]
    public async Task UpdateQuantityAsync_UnavailableProduct_ReturnsFailure()
    {
        var cart = CreateCart();
        cart.Items.First().Product.IsActive = false;

        _repository.Setup(r => r.GetCartByUserIdAsync(101))
            .ReturnsAsync(cart);

        var result = await CreateService()
            .UpdateQuantityAsync(101, 1, 2);

        Assert.False(result.Success);
        Assert.Equal("Product is unavailable.", result.Message);
    }

    [Fact]
    public async Task RemoveItemAsync_ValidItem_RemovesItem()
    {
        var cart = CreateCart();

        _repository.Setup(r => r.GetCartByUserIdAsync(101))
            .ReturnsAsync(cart);

        var result = await CreateService()
            .RemoveItemAsync(101, 1);

        Assert.True(result.Success);
        Assert.Empty(result.Cart!.Items);
        Assert.Equal(0, result.Cart.TotalAmount);
        _repository.Verify(r => r.SaveAsync(), Times.Once);
    }

    [Fact]
    public async Task RemoveItemAsync_ItemNotFound_ReturnsFailure()
    {
        var cart = CreateCart();

        _repository.Setup(r => r.GetCartByUserIdAsync(101))
            .ReturnsAsync(cart);

        var result = await CreateService()
            .RemoveItemAsync(101, 999);

        Assert.False(result.Success);
        Assert.Equal("Cart item not found.", result.Message);
    }
}
