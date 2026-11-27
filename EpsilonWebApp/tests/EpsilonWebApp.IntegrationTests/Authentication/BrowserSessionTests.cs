using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EpsilonWebApp.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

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

    [Fact]
    public async Task Cookie_alone_restores_the_browser_session_and_supplies_a_csrf_token()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = CreateClient(factory);
        using var exchange = await ExchangeAsync(client, TestClerkJwt.Create());
        exchange.EnsureSuccessStatusCode();

        using var response = await client.GetAsync("/api/auth/session", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var session = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(TestClerkJwt.UserId, session.GetProperty("userId").GetString());
        Assert.Equal(TestClerkJwt.SessionId, session.GetProperty("sessionId").GetString());
        Assert.InRange(session.GetProperty("expiresAtUtc").GetDateTimeOffset(),
            DateTimeOffset.UtcNow.AddMinutes(14), DateTimeOffset.UtcNow.AddMinutes(16));
        Assert.False(string.IsNullOrWhiteSpace(session.GetProperty("csrfToken").GetString()));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("bearer-only")]
    [InlineData("tampered")]
    [InlineData("expired")]
    public async Task Session_rejects_missing_or_invalid_cookies(string credential)
    {
        var clock = new TestClock();
        await using var baseFactory = new TestWebApplicationFactory();
        await using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.Configure<CookieAuthenticationOptions>("BrowserSession", options => options.TimeProvider = clock);
        }));
        using var client = CreateClient(factory);
        if (credential == "bearer-only")
            TestClerkJwt.Authenticate(client);
        if (credential == "tampered")
            client.DefaultRequestHeaders.Add("Cookie", SessionCookieName + "=tampered");
        if (credential == "expired")
        {
            using var exchange = await ExchangeAsync(client, TestClerkJwt.Create());
            exchange.EnsureSuccessStatusCode();
            clock.UtcNow = clock.UtcNow.AddMinutes(16);
        }

        using var response = await client.GetAsync("/api/auth/session", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Null(response.Headers.Location);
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

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
