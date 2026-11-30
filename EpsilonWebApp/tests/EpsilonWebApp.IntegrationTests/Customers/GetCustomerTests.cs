using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EpsilonWebApp.Domain.Customers;
using EpsilonWebApp.IntegrationTests.Authentication;

namespace EpsilonWebApp.IntegrationTests.Customers;

public sealed class GetCustomerTests : CustomerApiTest
{
    [Fact]
    public async Task Existing_customer_returns_all_customer_fields()
    {
        var customer = CreateCustomer(new CustomerDetails(
            CompanyName: "Acme",
            ContactName: "Alex",
            Address: "1 Main Street",
            City: "Athens",
            Region: "Attica",
            PostalCode: "105 57",
            Country: "Greece",
            Phone: "210 000 0000"));
        await SeedAsync(customer);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/customers/{customer.Id}");
        request.Headers.Add("Origin", TestClerkJwt.AuthorizedParty);
        using var response = await Client.SendAsync(request, CancellationToken);
        response.EnsureSuccessStatusCode();
        Assert.Contains("ETag", response.Headers.GetValues("Access-Control-Expose-Headers"));
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);

        Assert.Equal(customer.Id, payload.GetProperty("id").GetGuid());
        Assert.Equal(customer.CompanyName, payload.GetProperty("companyName").GetString());
        Assert.Equal(customer.ContactName, payload.GetProperty("contactName").GetString());
        Assert.Equal(customer.Address, payload.GetProperty("address").GetString());
        Assert.Equal(customer.City, payload.GetProperty("city").GetString());
        Assert.Equal(customer.Region, payload.GetProperty("region").GetString());
        Assert.Equal(customer.PostalCode, payload.GetProperty("postalCode").GetString());
        Assert.Equal(customer.Country, payload.GetProperty("country").GetString());
        Assert.Equal(customer.Phone, payload.GetProperty("phone").GetString());
    }

    [Fact]
    public async Task Unknown_id_returns_not_found_problem_details()
    {
        using var response = await Client.GetAsync($"/api/customers/{Guid.NewGuid()}", CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("Customer not found.", payload.GetProperty("title").GetString());
        Assert.Equal("customer.notFound", payload.GetProperty("code").GetString());
    }
}
