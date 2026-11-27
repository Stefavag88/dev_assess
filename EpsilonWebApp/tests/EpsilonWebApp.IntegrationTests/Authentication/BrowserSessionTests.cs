using System.Net;
using System.Net.Http.Headers;
using EpsilonWebApp.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EpsilonWebApp.IntegrationTests.Authentication;

public sealed class BrowserSessionTests
{
    private const string SessionCookieName = "__Host-Epsilon.Session";

    [Fact]
    public async Task Exchange_issues_a_cookie_that_cannot_authorize_customer_requests()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = CreateClient(factory);

        using var exchange = await ExchangeAsync(client, TestClerkJwt.Create());

        Assert.Equal(HttpStatusCode.NoContent, exchange.StatusCode);
        Assert.Empty(await exchange.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var cookie = Assert.Single(exchange.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith(SessionCookieName + "=", cookie);
        Assert.Contains("; path=/", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("; samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", cookie, StringComparison.OrdinalIgnoreCase);

        using var customer = await client.GetAsync("/api/customers", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, customer.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid-token")]
    public async Task Exchange_rejects_missing_or_invalid_tokens(string? token)
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = CreateClient(factory);

        using var response = await ExchangeAsync(client, token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, bool handleCookies = true) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = handleCookies
        });

    private static async Task<HttpResponseMessage> ExchangeAsync(HttpClient client, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/exchange");
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

}
