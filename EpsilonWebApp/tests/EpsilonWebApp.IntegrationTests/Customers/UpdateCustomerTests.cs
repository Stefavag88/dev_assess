using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EpsilonWebApp.Domain.Customers;

namespace EpsilonWebApp.IntegrationTests.Customers;

public sealed class UpdateCustomerTests : CustomerApiTest
{
    [Fact]
    public async Task Update_replaces_fields_for_the_customer_in_the_url()
    {
        var customer = new Customer { Id = Guid.NewGuid(), CompanyName = "Original", Phone = "Old phone" };
        var other = new Customer { Id = Guid.NewGuid(), CompanyName = "Other company" };
        await SeedAsync(customer, other);

        using var response = await Client.PutAsJsonAsync($"/api/customers/{customer.Id}",
            new { id = other.Id, companyName = "New name", city = "Athens" }, CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var updated = await Client.GetFromJsonAsync<JsonElement>($"/api/customers/{customer.Id}", CancellationToken);
        Assert.Equal(customer.Id, updated.GetProperty("id").GetGuid());
        Assert.Equal("New name", updated.GetProperty("companyName").GetString());
        Assert.Equal("Athens", updated.GetProperty("city").GetString());
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("phone").ValueKind);

        var untouched = await Client.GetFromJsonAsync<JsonElement>($"/api/customers/{other.Id}", CancellationToken);
        Assert.Equal(other.CompanyName, untouched.GetProperty("companyName").GetString());
    }

    [Fact]
    public async Task Update_with_an_unknown_id_returns_not_found()
    {
        using var response = await Client.PutAsJsonAsync($"/api/customers/{Guid.NewGuid()}",
            new { companyName = "Acme" }, CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("customer.notFound", problem.GetProperty("code").GetString());
    }
}
