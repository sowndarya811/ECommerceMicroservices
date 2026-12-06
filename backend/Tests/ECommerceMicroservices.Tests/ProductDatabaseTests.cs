using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;

namespace ECommerceMicroservices.Tests;

public class ProductDatabaseTests
{
    [Fact]
    public async Task ProductDatabase_ShouldBeConnected()
    {
        var options = new DbContextOptionsBuilder<ProductDbContext>()
            .UseSqlServer(
                "Server=(local)\\SQLEXPRESS;Database=ProductDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true")
            .Options;

        await using var context = new ProductDbContext(options);

        var isConnected = await context.Database.CanConnectAsync();

        Assert.True(isConnected);
    }
}
