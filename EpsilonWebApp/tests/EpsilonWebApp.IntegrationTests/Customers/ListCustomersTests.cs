using System.Net.Http.Json;
using System.Text.Json;
using EpsilonWebApp.Domain.Customers;

namespace EpsilonWebApp.IntegrationTests.Customers;

public sealed class ListCustomersTests : CustomerApiTest
{
    [Fact]
    public async Task Empty_list_uses_default_paging()
    {
        var page = await Client.GetFromJsonAsync<JsonElement>("/api/customers", CancellationToken);

        Assert.Equal(1, page.GetProperty("pageNumber").GetInt32());
        Assert.Equal(20, page.GetProperty("pageSize").GetInt32());
        Assert.Equal(0, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, page.GetProperty("totalPages").GetInt32());
        Assert.Empty(page.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Pages_are_ordered_by_company_and_id()
    {
        var first = CreateCustomer(new CustomerDetails(CompanyName: "Acme"), Guid.Parse("00000000-0000-0000-0000-000000000001"));
        var second = CreateCustomer(new CustomerDetails(CompanyName: "Acme"), Guid.Parse("00000000-0000-0000-0000-000000000002"));
        var third = CreateCustomer(new CustomerDetails(CompanyName: "Zenith"));
        await SeedAsync(third, second, first);

        var firstPage = await Client.GetFromJsonAsync<JsonElement>("/api/customers?pageNumber=1&pageSize=2", CancellationToken);
        var secondPage = await Client.GetFromJsonAsync<JsonElement>("/api/customers?pageNumber=2&pageSize=2", CancellationToken);

        Assert.Equal(3, firstPage.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, firstPage.GetProperty("totalPages").GetInt32());
        Assert.Equal(new[] { first.Id, second.Id }, firstPage.GetProperty("items").EnumerateArray()
            .Select(customer => customer.GetProperty("id").GetGuid()));
        Assert.Equal(third.Id, Assert.Single(secondPage.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
    }

    [Theory]
    [InlineData(0, 0, 1, 20)]
    [InlineData(1, 500, 1, 100)]
    public async Task Page_parameters_are_bounded(int pageNumber, int pageSize, int expectedNumber, int expectedSize)
    {
        var page = await Client.GetFromJsonAsync<JsonElement>(
            $"/api/customers?pageNumber={pageNumber}&pageSize={pageSize}", CancellationToken);

        Assert.Equal(expectedNumber, page.GetProperty("pageNumber").GetInt32());
        Assert.Equal(expectedSize, page.GetProperty("pageSize").GetInt32());
    }
}
