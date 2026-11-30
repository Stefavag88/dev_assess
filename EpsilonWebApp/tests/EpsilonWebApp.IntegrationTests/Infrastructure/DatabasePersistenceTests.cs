using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Domain.Customers;
using EpsilonWebApp.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EpsilonWebApp.IntegrationTests.Infrastructure;

public sealed class DatabasePersistenceTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Saving_duplicate_customer_details_through_the_context_translates_the_violation(bool saveAsync)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = new TestWebApplicationFactory();
        await factory.InitializeDatabaseAsync(cancellationToken);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var details = new CustomerDetails(CompanyName: "Acme", ContactName: "Alex", Phone: "123");
        db.Customers.Add(Customer.Create(Guid.NewGuid(), details).Value!);
        await db.SaveChangesAsync(cancellationToken);

        db.Customers.Add(Customer.Create(Guid.NewGuid(), details).Value!);
        var error = saveAsync
            ? await Assert.ThrowsAsync<UniqueConstraintViolationException>(() => db.SaveChangesAsync(cancellationToken))
            : Assert.Throws<UniqueConstraintViolationException>(() => db.SaveChanges());

        Assert.Equal(CustomerConstraints.Details, error.ConstraintId);
        Assert.IsType<DbUpdateException>(error.InnerException);
    }

    [Fact]
    public async Task Saving_a_duplicate_customer_id_leaves_the_original_database_error()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var factory = new TestWebApplicationFactory();
        await factory.InitializeDatabaseAsync(cancellationToken);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var id = Guid.NewGuid();
        var details = new CustomerDetails(CompanyName: "Acme", ContactName: "Alex", Phone: "123");
        db.Customers.Add(Customer.Create(id, details).Value!);
        await db.SaveChangesAsync(cancellationToken);
        db.ChangeTracker.Clear();

        db.Customers.Add(Customer.Create(id, details with { Phone = "456" }).Value!);

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(cancellationToken));
    }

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
