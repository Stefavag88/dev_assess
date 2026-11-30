using System.Net;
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
        var second = CreateCustomer(new CustomerDetails(CompanyName: "Acme", Phone: "456"), Guid.Parse("00000000-0000-0000-0000-000000000002"));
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

    [Fact]
    public async Task Sort_options_are_applied_in_the_order_requested()
    {
        var first = CreateCustomer(new CustomerDetails(CompanyName: "Zulu", City: "Paris"));
        var second = CreateCustomer(new CustomerDetails(CompanyName: "Acme", City: "Paris"));
        var third = CreateCustomer(new CustomerDetails(CompanyName: "Zenith", City: "Rome"));
        await SeedAsync(third, second, first);

        var page = await Client.GetFromJsonAsync<JsonElement>(
            "/api/customers?pageSize=2&sort=city:asc&sort=companyName:desc", CancellationToken);

        Assert.Equal(new[] { first.Id, second.Id }, page.GetProperty("items").EnumerateArray()
            .Select(customer => customer.GetProperty("id").GetGuid()));
    }

    [Theory]
    [InlineData("asc", false)]
    [InlineData("desc", true)]
    public async Task Requested_order_is_applied_before_paging(string direction, bool descending)
    {
        var first = CreateCustomer(new CustomerDetails(CompanyName: "Zulu", City: "Paris"),
            Guid.Parse("00000000-0000-0000-0000-000000000001"));
        var second = CreateCustomer(new CustomerDetails(CompanyName: "Bravo", City: "Paris"),
            Guid.Parse("00000000-0000-0000-0000-000000000002"));
        var third = CreateCustomer(new CustomerDetails(CompanyName: "Acme", City: "Rome"));
        await SeedAsync(third, second, first);

        var firstPage = await Client.GetFromJsonAsync<JsonElement>(
            $"/api/customers?pageNumber=1&pageSize=2&sort=city:{direction}", CancellationToken);
        var secondPage = await Client.GetFromJsonAsync<JsonElement>(
            $"/api/customers?pageNumber=2&pageSize=2&sort=city:{direction}", CancellationToken);

        var expectedFirstPage = descending ? new[] { third.Id, first.Id } : new[] { first.Id, second.Id };
        Assert.Equal(expectedFirstPage, firstPage.GetProperty("items").EnumerateArray()
            .Select(customer => customer.GetProperty("id").GetGuid()));
        Assert.Equal(descending ? second.Id : third.Id,
            Assert.Single(secondPage.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
    }

    [Theory]
    [InlineData("unknown:asc")]
    [InlineData("city:sideways")]
    [InlineData("city")]
    [InlineData("0:asc")]
    [InlineData("city:asc&sort=companyName:sideways")]
    public async Task Invalid_sort_returns_a_validation_problem(string sort)
    {
        using var response = await Client.GetAsync($"/api/customers?sort={sort}", CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);
        Assert.Equal("customer.invalidSort", problem.GetProperty("code").GetString());
        Assert.NotEmpty(problem.GetProperty("errors").GetProperty("sort").EnumerateArray());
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
