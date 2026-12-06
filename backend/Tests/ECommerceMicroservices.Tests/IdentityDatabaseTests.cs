using Microsoft.EntityFrameworkCore;
using IdentityService.Api.Data;

namespace ECommerceMicroservices.Tests;

public class IdentityDatabaseTests
{
    [Fact]
    public async Task IdentityDatabase_ShouldBeConnected()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseSqlServer(
                "Server=(local)\\SQLEXPRESS;Database=IdentityDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true")
            .Options;

        await using var context = new IdentityDbContext(options);

        var isConnected = await context.Database.CanConnectAsync();

        Assert.True(isConnected);
    }
}
