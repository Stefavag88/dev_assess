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
                new { companyName = $"Customer {index}", contactName = "Alex", phone = "123" }, CancellationToken);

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
        using var response = await Client.PostAsJsonAsync("/api/customers",
            new { companyName = "Acme", contactName = "Alex", phone = "123" }, CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal(JsonValueKind.Null, created.GetProperty("city").ValueKind);
        Assert.Equal(JsonValueKind.Null, created.GetProperty("address").ValueKind);
    }

    [Fact]
    public async Task Create_rejects_missing_and_whitespace_only_required_fields()
    {
        using var response = await Client.PostAsJsonAsync("/api/customers",
            new { companyName = "  ", phone = "\t" }, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        var fields = problem.GetProperty("errors").EnumerateObject().Select(error => error.Name).ToArray();
        Assert.Contains("companyName", fields, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("contactName", fields, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("phone", fields, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Create_rejects_an_existing_company_contact_and_phone_combination()
    {
        using var created = await Client.PostAsJsonAsync("/api/customers",
            new { companyName = "Acme", contactName = "Alex", phone = "123", city = "Athens" }, CancellationToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using var duplicate = await Client.PostAsJsonAsync("/api/customers",
            new { companyName = " Acme ", contactName = "Alex", phone = "123", city = "Paris" }, CancellationToken);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var problem = await duplicate.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("customer.duplicateDetails", problem.GetProperty("code").GetString());

        using var distinct = await Client.PostAsJsonAsync("/api/customers",
            new { companyName = "Acme", contactName = "Alex", phone = "456" }, CancellationToken);
        Assert.Equal(HttpStatusCode.Created, distinct.StatusCode);
    }

    [Theory]
    [InlineData(101, 1, 1, "CompanyName")]
    [InlineData(1, 101, 1, "ContactName")]
    [InlineData(1, 1, 51, "Phone")]
    public async Task Create_rejects_required_fields_over_their_length_limits(
        int companyNameLength, int contactNameLength, int phoneLength, string expectedField)
    {
        using var response = await Client.PostAsJsonAsync("/api/customers",
            new
            {
                companyName = new string('A', companyNameLength),
                contactName = new string('B', contactNameLength),
                phone = new string('1', phoneLength)
            }, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        var field = Assert.Single(problem.GetProperty("errors").EnumerateObject());
        Assert.Equal(expectedField, field.Name, ignoreCase: true);
        Assert.NotEmpty(field.Value.EnumerateArray());

        var page = await Client.GetFromJsonAsync<JsonElement>("/api/customers", CancellationToken);
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Create_normalizes_optional_fields_before_saving()
    {
        using var response = await Client.PostAsJsonAsync("/api/customers",
            new { companyName = "  Acme ", contactName = "  Alex  ", phone = "  +30 210 000 0000  ", city = " " },
            CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var location = Assert.IsType<Uri>(response.Headers.Location);
        var customer = await Client.GetFromJsonAsync<JsonElement>(location, CancellationToken);
        Assert.Equal("Acme", customer.GetProperty("companyName").GetString());
        Assert.Equal(JsonValueKind.Null, customer.GetProperty("city").ValueKind);
        Assert.Equal("Alex", customer.GetProperty("contactName").GetString());
        Assert.Equal("+30 210 000 0000", customer.GetProperty("phone").GetString());
    }
}
