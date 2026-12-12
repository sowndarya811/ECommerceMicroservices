using IdentityService.Api;
using IdentityService.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace ECommerceMicroservices.Tests.Integration;

public class IdentityServiceFactory
    : WebApplicationFactory<IntegrationTestEntryPoint>
{
    private readonly SqliteConnection _connection;

    private readonly string? _previousJwtKey =
        Environment.GetEnvironmentVariable("Jwt__Key");

    private readonly string? _previousJwtIssuer =
        Environment.GetEnvironmentVariable("Jwt__Issuer");

    private readonly string? _previousJwtAudience =
        Environment.GetEnvironmentVariable("Jwt__Audience");

    public IdentityServiceFactory()
    {
        Environment.SetEnvironmentVariable(
            "Jwt__Key",
            "IntegrationTestSigningKey-2026-Identity-Service");

        Environment.SetEnvironmentVariable(
            "Jwt__Issuer",
            "IdentityIntegrationTests");

        Environment.SetEnvironmentVariable(
            "Jwt__Audience",
            "IdentityIntegrationTests");

        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IdentityDbContext>();
            services.RemoveAll<DbContextOptions<IdentityDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<IdentityDbContext>>();

            services.AddDbContext<IdentityDbContext>(options =>
            {
                options.UseSqlite(_connection);
            });
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<IdentityDbContext>();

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
        }
    }
}
