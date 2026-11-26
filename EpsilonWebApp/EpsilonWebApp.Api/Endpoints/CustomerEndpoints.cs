using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Core.Common;

namespace EpsilonWebApp.Api.Endpoints;

public static class CustomerEndpoints
{
    public static void MapCustomerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customers").WithTags("Customers");

        group.MapGet("", async (
            ICustomerQueries queries,
            CancellationToken cancellationToken,
            int pageNumber = PagedRequest.DefaultPageNumber,
            int pageSize = PagedRequest.DefaultPageSize) =>
        {
            var page = await queries.GetPageAsync(new PagedRequest(pageNumber, pageSize), cancellationToken);
            return TypedResults.Ok(page);
        }).WithName("ListCustomers");
    }
}
