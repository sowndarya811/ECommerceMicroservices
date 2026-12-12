using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;

namespace ProductService.Api.Services;

public interface IIdentityServiceClient
{
    Task<int> GetCustomerCountAsync(
        CancellationToken cancellationToken = default);
}

public class IdentityServiceClient : IIdentityServiceClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public IdentityServiceClient(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpClientFactory = httpClientFactory;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<int> GetCustomerCountAsync(
        CancellationToken cancellationToken = default)
    {
        var authorizationHeader = _httpContextAccessor
            .HttpContext?.Request.Headers["Authorization"].ToString();

        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            throw new UnauthorizedAccessException(
                "Authorization token is missing.");
        }

        var client = _httpClientFactory.CreateClient("IdentityService");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/admin/customers/count");

        request.Headers.TryAddWithoutValidation(
            "Authorization",
            authorizationHeader);

        using var response = await client.SendAsync(
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<CustomerCountResponse>(
                cancellationToken: cancellationToken);

        return result?.TotalCustomers
            ?? throw new InvalidOperationException(
                "Invalid customer count response.");
    }

    private sealed class CustomerCountResponse
    {
        public int TotalCustomers { get; set; }
    }
}