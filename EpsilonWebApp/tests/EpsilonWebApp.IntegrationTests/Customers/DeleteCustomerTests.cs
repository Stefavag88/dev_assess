using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EpsilonWebApp.Domain.Customers;

namespace EpsilonWebApp.IntegrationTests.Customers;

public sealed class DeleteCustomerTests : CustomerApiTest
{
    [Fact]
    public async Task Delete_removes_only_the_requested_customer()
    {
        var customer = new Customer { Id = Guid.NewGuid(), CompanyName = "Delete me" };
        var other = new Customer { Id = Guid.NewGuid(), CompanyName = "Keep me" };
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
