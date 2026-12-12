using ProductService.Api;
using ProductService.Api.Data;
using ProductService.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace ECommerceMicroservices.Tests.Integration;

public class ProductServiceFactory
    : WebApplicationFactory<IntegrationTestEntryPoint>
{
    private readonly SqliteConnection _connection;

    private readonly string? _previousJwtKey =
        Environment.GetEnvironmentVariable("Jwt__Key");

    private readonly string? _previousJwtIssuer =
        Environment.GetEnvironmentVariable("Jwt__Issuer");

    private readonly string? _previousJwtAudience =
        Environment.GetEnvironmentVariable("Jwt__Audience");

    private readonly string? _previousIdentityServiceUrl =
        Environment.GetEnvironmentVariable("IdentityService__BaseUrl");

    public ProductServiceFactory()
    {
        Environment.SetEnvironmentVariable(
            "Jwt__Key",
            "IntegrationTestSigningKey-2026-Product-Service");

        Environment.SetEnvironmentVariable(
            "Jwt__Issuer",
            "ProductIntegrationTests");

        Environment.SetEnvironmentVariable(
            "Jwt__Audience",
            "ProductIntegrationTests");

        Environment.SetEnvironmentVariable(
            "IdentityService__BaseUrl",
            "http://localhost:5082/");

        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ProductDbContext>();
            services.RemoveAll<DbContextOptions<ProductDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ProductDbContext>>();

            services.AddDbContext<ProductDbContext>(options =>
            {
                options.UseSqlite(_connection);
            });

            services.RemoveAll<IIdentityServiceClient>();
            services.AddSingleton<IIdentityServiceClient, FakeIdentityServiceClient>();
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ProductDbContext>();

        dbContext.Database.EnsureCreated();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();

            Environment.SetEnvironmentVariable(
                "Jwt__Key", _previousJwtKey);

            Environment.SetEnvironmentVariable(
                "Jwt__Issuer", _previousJwtIssuer);

            Environment.SetEnvironmentVariable(
                "Jwt__Audience", _previousJwtAudience);

            Environment.SetEnvironmentVariable(
                "IdentityService__BaseUrl", _previousIdentityServiceUrl);
        }
    }
}

public class FakeIdentityServiceClient : IIdentityServiceClient
{
    public Task<int> GetCustomerCountAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(5);
    }
}
