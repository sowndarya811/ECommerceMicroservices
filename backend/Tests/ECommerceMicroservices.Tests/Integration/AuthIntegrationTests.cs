using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ECommerceMicroservices.Tests.Integration;

public class AuthIntegrationTests
    : IClassFixture<IdentityServiceFactory>
{
    private readonly HttpClient _client;

    public AuthIntegrationTests(IdentityServiceFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static object CreateRegisterRequest(string email)
    {
        return new
        {
            FullName = "Integration Test User",
            Email = email,
            Password = "Test@12345"
        };
    }

    [Fact]
    public async Task Register_ValidRequest_ReturnsOkWithToken()
    {
        var email = $"test_{Guid.NewGuid():N}@example.com";

        var response = await _client.PostAsJsonAsync(
            "/api/Auth/register",
            CreateRegisterRequest(email));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.True(document.RootElement.GetProperty("userId").GetInt32() > 0);
        Assert.Equal(email, document.RootElement.GetProperty("email").GetString());
        Assert.Equal("Customer", document.RootElement.GetProperty("role").GetString());

        Assert.False(string.IsNullOrWhiteSpace(
            document.RootElement.GetProperty("token").GetString()));
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        var email = $"duplicate_{Guid.NewGuid():N}@example.com";
        var request = CreateRegisterRequest(email);

        var firstResponse = await _client.PostAsJsonAsync(
            "/api/Auth/register", request);

        var secondResponse = await _client.PostAsJsonAsync(
            "/api/Auth/register", request);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsOkWithToken()
    {
        var email = $"login_{Guid.NewGuid():N}@example.com";
        var password = "Test@12345";

        await _client.PostAsJsonAsync(
            "/api/Auth/register",
            CreateRegisterRequest(email));

        var response = await _client.PostAsJsonAsync(
            "/api/Auth/login",
            new
            {
                Email = email,
                Password = password
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content);

        Assert.False(string.IsNullOrWhiteSpace(
            document.RootElement.GetProperty("token").GetString()));
    }

    [Fact]
    public async Task Login_InvalidPassword_ReturnsUnauthorized()
    {
        var email = $"invalid_{Guid.NewGuid():N}@example.com";

        await _client.PostAsJsonAsync(
            "/api/Auth/register",
            CreateRegisterRequest(email));

        var response = await _client.PostAsJsonAsync(
            "/api/Auth/login",
            new
            {
                Email = email,
                Password = "WrongPassword@123"
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_InvalidPassword_ReturnsBadRequest()
    {
        var email = $"weak_{Guid.NewGuid():N}@example.com";

        var response = await _client.PostAsJsonAsync(
            "/api/Auth/register",
            new
            {
                FullName = "Test User",
                Email = email,
                Password = "weak"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_InvalidEmail_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/Auth/register",
            new
            {
                FullName = "Test User",
                Email = "invalid-email",
                Password = "Test@12345"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
