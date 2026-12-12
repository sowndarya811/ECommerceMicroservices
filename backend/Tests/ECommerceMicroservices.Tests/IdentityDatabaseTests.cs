
using System.Data;
using Microsoft.EntityFrameworkCore;
using IdentityService.Api.Data;

namespace ECommerceMicroservices.Tests;

public class IdentityDatabaseTests
{
    [Fact]
    public async Task IdentityDatabase_ShouldBeConnected()
    {
        var connectionString =
            "Server=(local)\\SQLEXPRESS;Database=IdentityDB;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=60;Pooling=False";

        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var context = new IdentityDbContext(options);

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
                $"IdentityDB connection error: {ex}");
        }
    }
}
