using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EpsilonWebApp.Contracts.Authentication;
using EpsilonWebApp.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Microsoft.Net.Http.Headers;

namespace EpsilonWebApp.IntegrationTests.OpenApi;

public sealed class OpenApiTests
{
    [Fact]
    public async Task Development_document_describes_customer_updates_and_browser_sessions()
    {
        await using var factory = new TestWebApplicationFactory();
        await using var development = factory.WithWebHostBuilder(builder => builder.UseEnvironment(Environments.Development));
        using var client = CreateClient(development);
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.StartsWith("3.1.", document.GetProperty("openapi").GetString());
        var schemes = document.GetProperty("components").GetProperty("securitySchemes");
        Assert.Equal("bearer", schemes.GetProperty("ClerkBearer").GetProperty("scheme").GetString());
        var session = schemes.GetProperty("BrowserSession");
        Assert.Equal("cookie", session.GetProperty("in").GetString());
        Assert.Equal("__Host-Epsilon.Session", session.GetProperty("name").GetString());

        var paths = document.GetProperty("paths");
        var customers = paths.GetProperty("/api/customers");
        AssertSecurity(customers.GetProperty("get"), "ClerkBearer");
        AssertSecurity(customers.GetProperty("post"), "ClerkBearer");
        var customer = paths.GetProperty("/api/customers/{id}");
        var get = customer.GetProperty("get");
        AssertSecurity(get, "ClerkBearer");
        AssertSecurity(customer.GetProperty("delete"), "ClerkBearer");
        Assert.True(get.GetProperty("responses").GetProperty("200")
            .GetProperty("headers").TryGetProperty(HeaderNames.ETag, out _));
        var update = customer.GetProperty("put");
        AssertSecurity(update, "ClerkBearer");
        AssertRequiredHeader(update, HeaderNames.IfMatch);
        var responses = update.GetProperty("responses");
        foreach (var status in new[] { "400", "401", "412", "428" })
            Assert.True(responses.GetProperty(status).GetProperty("content").TryGetProperty("application/problem+json", out _));
        Assert.Equal(2, responses.GetProperty("400").GetProperty("content").GetProperty("application/problem+json")
            .GetProperty("schema").GetProperty("anyOf").GetArrayLength());

        AssertSecurity(paths.GetProperty("/api/auth/exchange").GetProperty("post"), "ClerkBearer");
        AssertSecurity(paths.GetProperty("/api/auth/session").GetProperty("get"), "BrowserSession");
        var logout = paths.GetProperty("/api/auth/logout").GetProperty("post");
        AssertSecurity(logout, "BrowserSession");
        AssertRequiredHeader(logout, BrowserSessionHeaders.Csrf);
    }

    [Fact]
    public async Task Production_does_not_expose_the_document()
    {
        await using var factory = new TestWebApplicationFactory();
        await using var production = factory.WithWebHostBuilder(builder => builder.UseEnvironment(Environments.Production));
        using var client = CreateClient(production);
        using var response = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static void AssertSecurity(JsonElement operation, string scheme)
    {
        var requirement = Assert.Single(operation.GetProperty("security").EnumerateArray());
        Assert.Equal(scheme, Assert.Single(requirement.EnumerateObject()).Name);
    }

    private static void AssertRequiredHeader(JsonElement operation, string name)
    {
        Assert.Contains(operation.GetProperty("parameters").EnumerateArray(), parameter =>
            parameter.GetProperty("name").GetString() == name
            && parameter.GetProperty("in").GetString() == "header"
            && parameter.GetProperty("required").GetBoolean());
    }
}
