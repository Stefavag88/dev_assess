using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EpsilonWebApp.Application.Customers.DeleteCustomer;
using EpsilonWebApp.Core.Customers;
using EpsilonWebApp.Domain.Customers;
using EpsilonWebApp.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.IntegrationTests.Customers;

public sealed class DeleteCustomerTests : CustomerApiTest
{
    [Fact]
    public async Task Delete_by_id_uses_the_current_row_after_a_concurrent_update()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(CancellationToken);
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;

        await using var first = new AppDbContext(options);
        await first.Database.EnsureCreatedAsync(CancellationToken);
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original"));
        first.Customers.Add(customer);
        await first.SaveChangesAsync(CancellationToken);

        await using var second = new AppDbContext(options);
        var concurrent = await second.Customers.SingleAsync(CancellationToken);
        Assert.True(concurrent.UpdateDetails(new CustomerDetails("Concurrent edit", "Alex", Phone: "123")).IsSuccess);
        await second.SaveChangesAsync(CancellationToken);

        var handler = new DeleteCustomerHandler(first);
        Assert.True((await handler.HandleAsync(customer.Id, CancellationToken)).IsSuccess);
        Assert.False(await second.Customers.AnyAsync(CancellationToken));
        Assert.Equal(CustomerErrors.NotFound, (await handler.HandleAsync(customer.Id, CancellationToken)).Error);
    }

    [Fact]
    public async Task Delete_removes_only_the_requested_customer()
    {
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Delete me"));
        var other = CreateCustomer(new CustomerDetails(CompanyName: "Keep me"));
        await SeedAsync(customer, other);
        var url = $"/api/customers/{customer.Id}";

        using var response = await Client.DeleteAsync(url, CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var deleted = await Client.GetAsync(url, CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, deleted.StatusCode);
        var untouched = await Client.GetFromJsonAsync<JsonElement>($"/api/customers/{other.Id}", CancellationToken);
        Assert.Equal(other.CompanyName, untouched.GetProperty("companyName").GetString());

        using var repeated = await Client.DeleteAsync(url, CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, repeated.StatusCode);
        var problem = await repeated.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("customer.notFound", problem.GetProperty("code").GetString());
    }
}
