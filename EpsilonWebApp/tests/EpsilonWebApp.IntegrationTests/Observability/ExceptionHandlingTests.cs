using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Contracts.Common;
using EpsilonWebApp.Core.Common;
using EpsilonWebApp.Core.Result;
using EpsilonWebApp.IntegrationTests.Authentication;
using EpsilonWebApp.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EpsilonWebApp.IntegrationTests.Observability;

public sealed class ExceptionHandlingTests
{
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task Unexpected_exceptions_return_safe_problem_details(string environment)
    {
        await using var baseFactory = new TestWebApplicationFactory();
        await using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICustomerQueries>();
                services.AddScoped<ICustomerQueries, ThrowingCustomerQueries>();
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        TestClerkJwt.Authenticate(client);

        var cancellationToken = TestContext.Current.CancellationToken;
        using var response = await client.GetAsync("/api/customers", cancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        Assert.Equal(500, problem.GetProperty("status").GetInt32());
        Assert.Equal("internal.error", problem.GetProperty("title").GetString());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
        Assert.DoesNotContain("Private failure detail", problem.GetRawText());
    }

    [Theory]
    [InlineData("Development", "/api/customers?pageSize=abc", HttpStatusCode.BadRequest)]
    [InlineData("Production", "/api/customers?pageSize=abc", HttpStatusCode.BadRequest)]
    [InlineData("Production", "/api/missing", HttpStatusCode.NotFound)]
    public async Task Empty_error_responses_include_problem_details(string environment, string path, HttpStatusCode status)
    {
        await using var baseFactory = new TestWebApplicationFactory();
        await using var factory = baseFactory.WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        TestClerkJwt.Authenticate(client);

        var cancellationToken = TestContext.Current.CancellationToken;
        using var response = await client.GetAsync(path, cancellationToken);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
        Assert.False(problem.TryGetProperty("exception", out _));
    }

    private sealed class ThrowingCustomerQueries : ICustomerQueries
    {
        public Task<Result<PagedResult<CustomerDto>>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Private failure detail");

        public Task<CustomerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
