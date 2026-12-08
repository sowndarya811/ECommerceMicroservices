
using IdentityService.Api.Controllers;
using IdentityService.Api.Data;
using IdentityService.Api.DTOs;
using IdentityService.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace ECommerceMicroservices.Tests;

public class AuthControllerTests
{
    private const string JwtKey =
        "ThisIsATestSecretKeyForJwtSigning12345678901234567890";

    private static IdentityDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new IdentityDbContext(options);
    }

    private static AuthController CreateController(
        IdentityDbContext context)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = JwtKey,
            ["Jwt:Issuer"] = "ECommerceIdentity",
            ["Jwt:Audience"] = "ECommerceUsers"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        return new AuthController(context, configuration);
    }

    private static async Task<Role> AddCustomerRole(
        IdentityDbContext context)
    {
        var role = new Role
        {
            RoleId = 2,
            RoleName = "Customer"
        };

        context.Roles.Add(role);
        await context.SaveChangesAsync();

        return role;
    }

    [Fact]
    public async Task Register_ValidDetails_ShouldCreateUserAndReturnToken()
    {
        await using var context = CreateContext();
        await AddCustomerRole(context);

        var controller = CreateController(context);

        var request = new RegisterRequest
        {
            FullName = "Test Customer",
            Email = "customer@example.com",
            Password = "Password@123"
        };

        var result = await controller.Register(request);

        var response = Assert.IsType<OkObjectResult>(result);
        var authResponse = Assert.IsType<AuthResponse>(response.Value);

        Assert.Equal("customer@example.com", authResponse.Email);
        Assert.Equal("Customer", authResponse.Role);
        Assert.False(string.IsNullOrWhiteSpace(authResponse.Token));

        var savedUser = await context.Users.SingleAsync();

        Assert.NotEqual(request.Password, savedUser.PasswordHash);

        var hasher = new PasswordHasher<User>();
        var verification = hasher.VerifyHashedPassword(
            savedUser,
            savedUser.PasswordHash,
            request.Password);

        Assert.NotEqual(
            PasswordVerificationResult.Failed,
            verification);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ShouldReturnConflict()
    {
        await using var context = CreateContext();
        await AddCustomerRole(context);

        context.Users.Add(new User
        {
            FullName = "Existing Customer",
            Email = "customer@example.com",
            PasswordHash = "existing-hash",
            RoleId = 2,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var result = await controller.Register(new RegisterRequest
        {
            FullName = "Another Customer",
            Email = "customer@example.com",
            Password = "Password@123"
        });

        Assert.IsType<ConflictObjectResult>(result);
        Assert.Single(await context.Users.ToListAsync());
    }

    [Fact]
    public async Task Register_InvalidEmail_ShouldReturnBadRequest()
    {
        await using var context = CreateContext();
        await AddCustomerRole(context);

        var controller = CreateController(context);

        var result = await controller.Register(new RegisterRequest
        {
            FullName = "Test Customer",
            Email = "invalid-email",
            Password = "Password@123"
        });

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(await context.Users.ToListAsync());
    }

    [Fact]
    public async Task Register_WeakPassword_ShouldReturnBadRequest()
    {
        await using var context = CreateContext();
        await AddCustomerRole(context);

        var controller = CreateController(context);

        var result = await controller.Register(new RegisterRequest
        {
            FullName = "Test Customer",
            Email = "customer@example.com",
            Password = "weak"
        });

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(await context.Users.ToListAsync());
    }

    [Fact]
    public async Task Login_ValidCredentials_ShouldReturnJwt()
    {
        await using var context = CreateContext();

        var role = await AddCustomerRole(context);

        var user = new User
        {
            FullName = "Test Customer",
            Email = "customer@example.com",
            RoleId = role.RoleId,
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = new PasswordHasher<User>()
            .HashPassword(user, "Password@123");

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var result = await controller.Login(new LoginRequest
        {
            Email = "customer@example.com",
            Password = "Password@123"
        });

        var response = Assert.IsType<OkObjectResult>(result);
        var authResponse = Assert.IsType<AuthResponse>(response.Value);

        Assert.Equal("Customer", authResponse.Role);

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.ReadJwtToken(authResponse.Token);

        Assert.Equal("ECommerceIdentity", token.Issuer);
        Assert.Equal("ECommerceUsers", token.Audiences.Single());
        Assert.Contains(token.Claims, c =>
            c.Type == ClaimTypes.Role && c.Value == "Customer");
    }

    [Fact]
    public async Task Login_InvalidPassword_ShouldReturnUnauthorized()
    {
        await using var context = CreateContext();

        var role = await AddCustomerRole(context);

        var user = new User
        {
            FullName = "Test Customer",
            Email = "customer@example.com",
            RoleId = role.RoleId,
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = new PasswordHasher<User>()
            .HashPassword(user, "Password@123");

        context.Users.Add(user);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var result = await controller.Login(new LoginRequest
        {
            Email = "customer@example.com",
            Password = "WrongPassword@123"
        });

        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public async Task Login_UnknownEmail_ShouldReturnUnauthorized()
    {
        await using var context = CreateContext();

        var controller = CreateController(context);

        var result = await controller.Login(new LoginRequest
        {
            Email = "unknown@example.com",
            Password = "Password@123"
        });

        Assert.IsType<UnauthorizedObjectResult>(result);
    }
}