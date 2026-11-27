using System.Net;
using System.Net.Http.Headers;
using EpsilonWebApp.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EpsilonWebApp.IntegrationTests.Authentication;

public sealed class CustomerAuthorizationTests
{
    private const string CustomerPath = "/api/customers/00000000-0000-0000-0000-000000000001";

    [Theory]
    [InlineData("GET", "/api/customers")]
    [InlineData("GET", CustomerPath)]
    [InlineData("POST", "/api/customers")]
    [InlineData("PUT", CustomerPath)]
    [InlineData("DELETE", CustomerPath)]
    public async Task Customer_routes_require_a_bearer_token(string method, string path)
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = CreateClient(factory);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var challenge = Assert.Single(response.Headers.WwwAuthenticate);
        Assert.Equal("Bearer", challenge.Scheme);
        Assert.Null(challenge.Parameter);
        Assert.Null(response.Headers.Location);
    }

    [Theory]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("signature")]
    [InlineData("authorized-party")]
    [InlineData("missing-authorized-party")]
    [InlineData("missing-subject")]
    [InlineData("missing-session-id")]
    [InlineData("expired")]
    [InlineData("not-yet-valid")]
    [InlineData("pending")]
    [InlineData("malformed")]
    public async Task Invalid_bearer_credentials_return_unauthorized(string failure)
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = CreateClient(factory);
        var now = DateTime.UtcNow;
        var token = failure switch
        {
            "issuer" => TestClerkJwt.Create(issuer: "https://another-issuer.test"),
            "audience" => TestClerkJwt.Create(audience: "another-api"),
            "signature" => TestClerkJwt.Create(wrongKey: true),
            "authorized-party" => TestClerkJwt.Create(authorizedParty: "https://untrusted.test"),
            "missing-authorized-party" => TestClerkJwt.Create(authorizedParty: null),
            "missing-subject" => TestClerkJwt.Create(subject: null),
            "missing-session-id" => TestClerkJwt.Create(sessionId: null),
            "expired" => TestClerkJwt.Create(notBefore: now.AddMinutes(-2), expires: now.AddMinutes(-1)),
            "not-yet-valid" => TestClerkJwt.Create(notBefore: now.AddMinutes(1)),
            "pending" => TestClerkJwt.Create(status: "pending"),
            _ => "invalid-token"
        };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.GetAsync("/api/customers", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(Assert.Single(response.Headers.WwwAuthenticate).Parameter);
    }

    private static HttpClient CreateClient(TestWebApplicationFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
}
