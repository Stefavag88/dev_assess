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
            new { id = other.Id, companyName = "  New name  ", contactName = "Alex", phone = "New phone", city = "Athens" },
            CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var updated = await Client.GetFromJsonAsync<JsonElement>($"/api/customers/{customer.Id}", CancellationToken);
        Assert.Equal(customer.Id, updated.GetProperty("id").GetGuid());
        Assert.Equal("New name", updated.GetProperty("companyName").GetString());
        Assert.Equal("Athens", updated.GetProperty("city").GetString());
        Assert.Equal("New phone", updated.GetProperty("phone").GetString());

        var untouched = await Client.GetFromJsonAsync<JsonElement>($"/api/customers/{other.Id}", CancellationToken);
        Assert.Equal(other.CompanyName, untouched.GetProperty("companyName").GetString());
    }

    [Fact]
    public async Task Update_can_clear_optional_fields_by_omitting_them()
    {
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original", Address: "Old address"));
        await SeedAsync(customer);
        var url = $"/api/customers/{customer.Id}";

        using var response = await Client.PutAsJsonAsync(url,
            new { companyName = "Original", contactName = "Alex", phone = "123", city = "  Athens  " }, CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var updated = await Client.GetFromJsonAsync<JsonElement>(url, CancellationToken);
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("address").ValueKind);
        Assert.Equal("Athens", updated.GetProperty("city").GetString());
    }

    [Fact]
    public async Task Update_rejects_a_missing_required_phone()
    {
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original"));
        await SeedAsync(customer);

        using var response = await Client.PutAsJsonAsync($"/api/customers/{customer.Id}",
            new { companyName = "Updated", contactName = "Alex" }, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_rejects_another_customers_details_and_allows_saving_its_own()
    {
        var first = CreateCustomer(new CustomerDetails(CompanyName: "First"));
        var second = CreateCustomer(new CustomerDetails(CompanyName: "Second"));
        await SeedAsync(first, second);
        var url = $"/api/customers/{second.Id}";

        using var conflict = await Client.PutAsJsonAsync(url,
            new { companyName = "First", contactName = "Alex", phone = "123" }, CancellationToken);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

        using var unchanged = await Client.PutAsJsonAsync(url,
            new { companyName = "Second", contactName = "Alex", phone = "123" }, CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, unchanged.StatusCode);
    }

    [Fact]
    public async Task Update_rejects_a_company_name_over_100_characters()
    {
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original"));
        await SeedAsync(customer);
        var url = $"/api/customers/{customer.Id}";

        using var response = await Client.PutAsJsonAsync(url,
            new { companyName = new string('A', 101), contactName = "Alex", phone = "123" }, CancellationToken);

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
            new { companyName = "Acme", contactName = "Alex", phone = "123" }, CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("customer.notFound", problem.GetProperty("code").GetString());
    }
}
