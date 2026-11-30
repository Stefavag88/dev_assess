using EpsilonWebApp.Domain.Customers;
using EpsilonWebApp.Infrastructure;
using EpsilonWebApp.IntegrationTests.Authentication;
using EpsilonWebApp.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EpsilonWebApp.IntegrationTests.Customers;

public abstract class CustomerApiTest : IAsyncLifetime
{
    private readonly TestWebApplicationFactory _factory = new();

    protected HttpClient Client { get; private set; } = null!;
    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    protected static Customer CreateCustomer(CustomerDetails details, Guid? id = null) =>
        Customer.Create(id ?? Guid.NewGuid(), details with
        {
            ContactName = details.ContactName ?? "Alex",
            Phone = details.Phone ?? "123"
        }).Value!;

    public async ValueTask InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync(CancellationToken);
        Client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        TestClerkJwt.Authenticate(Client);
    }

    protected async Task SeedAsync(params Customer[] customers)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Customers.AddRange(customers);
        await db.SaveChangesAsync(CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        Client?.Dispose();
        await _factory.DisposeAsync();
    }
}
