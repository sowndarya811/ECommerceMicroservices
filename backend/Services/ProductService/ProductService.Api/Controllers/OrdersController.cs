
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.Api.DTOs;
using ProductService.Api.Services;

namespace ProductService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    private int GetUserId()
    {
        var userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier) ??
            User.FindFirstValue("sub") ??
            User.FindFirstValue("nameid") ??
            User.FindFirstValue("userId");

        return int.TryParse(userId, out var id) ? id : 0;
    }

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout(
        [FromBody] CheckoutRequestDto request)
    {
        var userId = GetUserId();

        if (userId <= 0)
            return Unauthorized(new { message = "Invalid user identity." });

        var result = await _orderService.CheckoutAsync(userId, request);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(new
        {
            message = result.Message,
            order = result.Order
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetOrderHistory()
    {
        var userId = GetUserId();

        if (userId <= 0)
            return Unauthorized();

        var orders = await _orderService.GetOrderHistoryAsync(userId);

        return Ok(orders);
    }

    [HttpGet("{orderId:int}")]
    public async Task<IActionResult> GetOrderById(int orderId)
    {
        var userId = GetUserId();

        if (userId <= 0)
            return Unauthorized();

        var order = await _orderService.GetOrderByIdAsync(userId, orderId);

        if (order == null)
            return NotFound(new { message = "Order not found." });

        return Ok(order);
    }

    [HttpPut("{orderId:int}/cancel")]
    public async Task<IActionResult> CancelOrder(int orderId)
    {
        var userId = GetUserId();

        if (userId <= 0)
            return Unauthorized();

        var result = await _orderService.CancelOrderAsync(userId, orderId);

        if (!result.Success)
            return BadRequest(new { message = result.Message });

        return Ok(new { message = result.Message });
    }
}
