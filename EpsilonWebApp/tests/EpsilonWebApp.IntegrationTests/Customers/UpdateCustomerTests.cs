using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Customers.UpdateCustomer;
using EpsilonWebApp.Core.Customers;
using EpsilonWebApp.Domain.Customers;
using EpsilonWebApp.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.IntegrationTests.Customers;

public sealed class UpdateCustomerTests : CustomerApiTest
{
    [Fact]
    public async Task Update_rejects_an_etag_with_different_casing()
    {
        var details = new CustomerDetails(CompanyName: "Original");
        var customer = CreateCustomer(details);
        while (customer.Revision.ToString("D") == customer.Revision.ToString("D").ToUpperInvariant())
            customer = CreateCustomer(details);

        await SeedAsync(customer);
        var revision = await GetRevisionAsync(customer.Id);

        using var response = await PutCustomerAsync(customer.Id,
            new { companyName = "Updated", contactName = "Alex", phone = "123" }, revision.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("customer.staleRevision", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Update_rejects_an_older_revision_and_preserves_the_saved_details()
    {
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original"));
        await SeedAsync(customer);

        var revision = await GetRevisionAsync(customer.Id);
        using var firstUpdate = await PutCustomerAsync(customer.Id,
            new { companyName = "First edit", contactName = "Alex", phone = "123" }, revision);
        Assert.Equal(HttpStatusCode.NoContent, firstUpdate.StatusCode);

        using var staleUpdate = await PutCustomerAsync(customer.Id,
            new { companyName = "Second edit", contactName = "Alex", phone = "123" }, revision);
        Assert.Equal(HttpStatusCode.PreconditionFailed, staleUpdate.StatusCode);
        var problem = await staleUpdate.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("customer.staleRevision", problem.GetProperty("code").GetString());

        using var latest = await Client.GetAsync($"/api/customers/{customer.Id}", CancellationToken);
        latest.EnsureSuccessStatusCode();
        Assert.NotEqual(revision, latest.Headers.ETag?.ToString());
        var saved = await latest.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("First edit", saved.GetProperty("companyName").GetString());
    }

    [Fact]
    public async Task Update_rejects_a_concurrent_write_after_loading_the_customer()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync(CancellationToken);
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;

        await using var first = new AppDbContext(options);
        await first.Database.EnsureCreatedAsync(CancellationToken);
        var loaded = CreateCustomer(new CustomerDetails(CompanyName: "Original"));
        first.Customers.Add(loaded);
        await first.SaveChangesAsync(CancellationToken);
        var revision = loaded.Revision;

        await using var second = new AppDbContext(options);
        var concurrent = await second.Customers.SingleAsync(CancellationToken);
        Assert.True(concurrent.UpdateDetails(new CustomerDetails("Concurrent edit", "Alex", Phone: "123")).IsSuccess);
        await second.SaveChangesAsync(CancellationToken);

        var request = new CustomerWriteRequest("Stale edit", "Alex", null, null, null, null, null, "123");
        var result = await new UpdateCustomerHandler(first).HandleAsync(loaded.Id, revision, request, CancellationToken);

        Assert.Equal(CustomerErrors.StaleRevision, result.Error);
        var saved = await second.Customers.AsNoTracking().SingleAsync(CancellationToken);
        Assert.Equal("Concurrent edit", saved.CompanyName);
    }

    [Fact]
    public async Task Update_without_if_match_requires_a_precondition()
    {
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original"));
        await SeedAsync(customer);

        using var response = await Client.PutAsJsonAsync($"/api/customers/{customer.Id}",
            new { companyName = "Updated", contactName = "Alex", phone = "123" }, CancellationToken);

        Assert.Equal((HttpStatusCode)428, response.StatusCode);
    }

    [Theory]
    [InlineData("*")]
    [InlineData("W/\"a7796313-4f26-4d3e-8435-6d3e94ad745e\"")]
    [InlineData("\"a7796313-4f26-4d3e-8435-6d3e94ad745e\", \"a7796313-4f26-4d3e-8435-6d3e94ad745e\"")]
    public async Task Update_requires_a_single_strong_customer_etag(string revision)
    {
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original"));
        await SeedAsync(customer);

        using var response = await PutCustomerAsync(customer.Id,
            new { companyName = "Updated", contactName = "Alex", phone = "123" }, revision);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_replaces_fields_for_the_customer_in_the_url()
    {
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original", Phone: "Old phone"));
        var other = CreateCustomer(new CustomerDetails(CompanyName: "Other company"));
        await SeedAsync(customer, other);

        using var response = await PutCustomerAsync(customer.Id,
            new { id = other.Id, companyName = "  New name  ", contactName = "Alex", phone = "New phone", city = "Athens" },
            await GetRevisionAsync(customer.Id));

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

        using var response = await PutCustomerAsync(customer.Id,
            new { companyName = "Original", contactName = "Alex", phone = "123", city = "  Athens  " },
            await GetRevisionAsync(customer.Id));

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

        using var response = await PutCustomerAsync(customer.Id,
            new { companyName = "Updated", contactName = "Alex" }, await GetRevisionAsync(customer.Id));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Update_rejects_another_customers_details_and_allows_saving_its_own()
    {
        var first = CreateCustomer(new CustomerDetails(CompanyName: "First"));
        var second = CreateCustomer(new CustomerDetails(CompanyName: "Second"));
        await SeedAsync(first, second);
        var revision = await GetRevisionAsync(second.Id);

        using var conflict = await PutCustomerAsync(second.Id,
            new { companyName = "First", contactName = "Alex", phone = "123" }, revision);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

        using var unchanged = await PutCustomerAsync(second.Id,
            new { companyName = "Second", contactName = "Alex", phone = "123" }, revision);
        Assert.Equal(HttpStatusCode.NoContent, unchanged.StatusCode);
    }

    [Fact]
    public async Task Update_rejects_a_company_name_over_100_characters()
    {
        var customer = CreateCustomer(new CustomerDetails(CompanyName: "Original"));
        await SeedAsync(customer);
        var url = $"/api/customers/{customer.Id}";

        using var response = await PutCustomerAsync(customer.Id,
            new { companyName = new string('A', 101), contactName = "Alex", phone = "123" },
            await GetRevisionAsync(customer.Id));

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
        using var response = await PutCustomerAsync(Guid.NewGuid(),
            new { companyName = "Acme", contactName = "Alex", phone = "123" }, $"\"{Guid.NewGuid():D}\"");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("customer.notFound", problem.GetProperty("code").GetString());
    }

    private async Task<string> GetRevisionAsync(Guid id)
    {
        using var response = await Client.GetAsync($"/api/customers/{id}", CancellationToken);
        response.EnsureSuccessStatusCode();
        var revision = Assert.IsType<System.Net.Http.Headers.EntityTagHeaderValue>(response.Headers.ETag);
        Assert.False(revision.IsWeak);
        Assert.True(Guid.TryParseExact(revision.Tag.Trim('"'), "D", out var value));
        Assert.NotEqual(Guid.Empty, value);
        return revision.ToString();
    }

    private async Task<HttpResponseMessage> PutCustomerAsync(Guid id, object body, string revision)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/customers/{id}")
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.TryAddWithoutValidation("If-Match", revision);
        return await Client.SendAsync(request, CancellationToken);
    }
}
