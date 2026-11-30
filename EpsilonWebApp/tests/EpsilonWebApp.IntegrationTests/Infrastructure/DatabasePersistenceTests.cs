using EpsilonWebApp.Domain.Customers;
using EpsilonWebApp.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EpsilonWebApp.IntegrationTests.Infrastructure;

public sealed class DatabasePersistenceTests
{
    [Fact]
    public async Task Test_host_persists_customers_across_scopes()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = new TestWebApplicationFactory();
        await factory.InitializeDatabaseAsync(cancellationToken);

        var customer = Customer.Create(Guid.NewGuid(),
            new CustomerDetails(CompanyName: "Test Company", ContactName: "Alex", Phone: "123")).Value!;
        await using (var writeScope = factory.Services.CreateAsyncScope())
        {
            var db = writeScope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(db.Database.IsSqlite());
            db.Customers.Add(customer);
            await db.SaveChangesAsync(cancellationToken);
        }

        await using var readScope = factory.Services.CreateAsyncScope();
        var readDb = readScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await readDb.Customers.AsNoTracking().SingleAsync(
            item => item.Id == customer.Id, cancellationToken);

        Assert.NotEqual(Guid.Empty, saved.Id);
        Assert.Equal(customer.CompanyName, saved.CompanyName);
    }
}
