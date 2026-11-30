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
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original", Phone: "Old phone"));
        var other = CreateCustomer(new CustomerDetails(CompanyName: "Other company"));
        await SeedAsync(customer, other);

        using var response = await Client.PutAsJsonAsync($"/api/customers/{customer.Id}",
            new { id = other.Id, companyName = "  New name  ", city = "Athens" }, CancellationToken);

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
    public async Task Update_can_clear_company_name_by_omitting_it()
    {
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original"));
        await SeedAsync(customer);
        var url = $"/api/customers/{customer.Id}";

        using var response = await Client.PutAsJsonAsync(url, new { city = "  Athens  " }, CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var updated = await Client.GetFromJsonAsync<JsonElement>(url, CancellationToken);
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("companyName").ValueKind);
        Assert.Equal("Athens", updated.GetProperty("city").GetString());
    }

    [Fact]
    public async Task Update_rejects_a_company_name_over_100_characters()
    {
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original"));
        await SeedAsync(customer);
        var url = $"/api/customers/{customer.Id}";

        using var response = await Client.PutAsJsonAsync(url,
            new { companyName = new string('A', 101) }, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        var field = Assert.Single(problem.GetProperty("errors").EnumerateObject());
        Assert.Equal("CompanyName", field.Name, ignoreCase: true);
        Assert.NotEmpty(field.Value.EnumerateArray());

        var saved = await Client.GetFromJsonAsync<JsonElement>(url, CancellationToken);
        Assert.Equal("Original", saved.GetProperty("companyName").GetString());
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
