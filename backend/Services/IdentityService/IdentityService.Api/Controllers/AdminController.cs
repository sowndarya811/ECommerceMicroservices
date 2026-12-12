using IdentityService.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IdentityDbContext _context;

    public AdminController(IdentityDbContext context)
    {
        _context = context;
    }

    [HttpGet("customers/count")]
    public async Task<IActionResult> GetCustomerCount()
    {
        var totalCustomers = await _context.Users
            .AsNoTracking()
            .CountAsync(u =>
                u.IsActive &&
                u.Role.RoleName == "Customer");

        return Ok(new
        {
            totalCustomers
        });
    }
}