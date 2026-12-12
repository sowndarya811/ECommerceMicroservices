
using System.Data;
using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;

namespace ECommerceMicroservices.Tests;

public class ProductDatabaseTests
{
    [Fact]
    public async Task ProductDatabase_ShouldBeConnected()
    {
        var connectionString =
            "Server=(local)\\SQLEXPRESS;Database=ProductDB;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=10";

        var options = new DbContextOptionsBuilder<ProductDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var context = new ProductDbContext(options);

        var connection = context.Database.GetDbConnection();

        try
        {
            await connection.OpenAsync();

            Assert.Equal(
                ConnectionState.Open,
                connection.State);
        }
        catch (Exception ex)
        {
            Assert.Fail(
                $"Actual SQL Server connection error: {ex}");
        }
    }
}
