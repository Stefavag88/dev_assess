using System.Data.SqlTypes;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EpsilonWebApp.IntegrationTests.Customers;

public sealed class CreateCustomerTests : CustomerApiTest
{
    [Fact]
    public async Task Create_returns_the_saved_customer_and_its_location()
    {
        var request = new
        {
            companyName = new string('A', 100),
            contactName = "Alex",
            address = "1 Main Street",
            city = "Athens",
            region = "Attica",
            postalCode = "105 57",
            country = "Greece",
            phone = "210 000 0000"
        };
        using var response = await Client.PostAsJsonAsync("/api/customers", request, CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        var id = created.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        var location = Assert.IsType<Uri>(response.Headers.Location);
        Assert.Equal($"/api/customers/{id}", new Uri(Client.BaseAddress!, location).AbsolutePath);
        foreach (var field in JsonSerializer.SerializeToElement(request).EnumerateObject())
        {
            Assert.Equal(field.Value.GetString(), created.GetProperty(field.Name).GetString());
        }

        var saved = await Client.GetFromJsonAsync<JsonElement>(location, CancellationToken);
        Assert.True(JsonElement.DeepEquals(created, saved));
    }

    [Fact]
    public async Task Create_generates_ids_in_sql_server_sort_order()
    {
        var previousId = new SqlGuid(Guid.Empty);
        for (var index = 0; index < 12; index++)
        {
            using var response = await Client.PostAsJsonAsync("/api/customers",
                new { companyName = $"Customer {index}" }, CancellationToken);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var created = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
            var id = new SqlGuid(created.GetProperty("id").GetGuid());
            Assert.True(id.CompareTo(previousId) > 0, $"Expected {id} to sort after {previousId} in SQL Server.");
            previousId = id;
        }
    }

    [Fact]
    public async Task Create_allows_omitted_customer_fields()
    {
        using var response = await Client.PostAsJsonAsync("/api/customers", new { city = "Athens" }, CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal(JsonValueKind.Null, created.GetProperty("companyName").ValueKind);
        Assert.Equal(JsonValueKind.Null, created.GetProperty("phone").ValueKind);
    }

    [Fact]
    public async Task Create_rejects_a_company_name_over_100_characters()
    {
        using var response = await Client.PostAsJsonAsync("/api/customers",
            new { companyName = new string('A', 101) }, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        var field = Assert.Single(problem.GetProperty("errors").EnumerateObject());
        Assert.Equal("CompanyName", field.Name, ignoreCase: true);
        Assert.NotEmpty(field.Value.EnumerateArray());

        var page = await Client.GetFromJsonAsync<JsonElement>("/api/customers", CancellationToken);
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Create_normalizes_optional_fields_before_saving()
    {
        using var response = await Client.PostAsJsonAsync("/api/customers",
            new { companyName = "  ", contactName = "  Alex  ", phone = "  +30 210 000 0000  " },
            CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var location = Assert.IsType<Uri>(response.Headers.Location);
        var customer = await Client.GetFromJsonAsync<JsonElement>(location, CancellationToken);
        Assert.Equal(JsonValueKind.Null, customer.GetProperty("companyName").ValueKind);
        Assert.Equal("Alex", customer.GetProperty("contactName").GetString());
        Assert.Equal("+30 210 000 0000", customer.GetProperty("phone").GetString());
    }
}
