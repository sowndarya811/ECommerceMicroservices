
using IdentityService.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Api.Data;

public static class AdminSeeder
{
    public static async Task SeedAsync(
        IdentityDbContext context,
        IConfiguration configuration)
    {
        var fullName = configuration["SeedAdmin:FullName"];
        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(fullName) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Admin seed configuration is missing.");
        }

        email = email.Trim().ToLowerInvariant();

        var adminRole = await context.Roles
            .FirstOrDefaultAsync(r => r.RoleName == "Admin");

        if (adminRole == null)
        {
            throw new InvalidOperationException(
                "Admin role not found.");
        }

        var existingUser = await context.Users
            .FirstOrDefaultAsync(u => u.Email == email);

        if (existingUser != null)
        {
            if (existingUser.RoleId != adminRole.RoleId)
            {
                throw new InvalidOperationException(
                    "The configured Admin email already belongs to a non-Admin user.");
            }

            return;
        }

        var admin = new User
        {
            FullName = fullName.Trim(),
            Email = email,
            RoleId = adminRole.RoleId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var passwordHasher = new PasswordHasher<User>();

        admin.PasswordHash = passwordHasher.HashPassword(
            admin,
            password);

        context.Users.Add(admin);

        await context.SaveChangesAsync();
    }
}
