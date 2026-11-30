using EpsilonWebApp.Api.Authentication;
using EpsilonWebApp.Api.Extensions;
using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Customers.CreateCustomer;
using EpsilonWebApp.Application.Customers.DeleteCustomer;
using EpsilonWebApp.Application.Customers.UpdateCustomer;
using EpsilonWebApp.Contracts.Common;
using EpsilonWebApp.Contracts.Customers;
using EpsilonWebApp.Core.Customers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace EpsilonWebApp.Api.Endpoints;

public static class CustomerEndpoints
{
    public static void MapCustomerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customers")
            .WithTags("Customers")
            .RequireAuthorization(AuthSchemes.ClerkBearer);

        group.MapGet("", async (
            ICustomerQueries queries,
            CancellationToken cancellationToken,
            [FromQuery] string[]? sort,
            int pageNumber = PagedRequest.DefaultPageNumber,
            int pageSize = PagedRequest.DefaultPageSize) =>
        {
            if (!ModelBindingExtensions.TryBindPagedRequest(pageNumber, pageSize, sort, out var request))
                return CustomerErrors.InvalidSortSyntax.ToProblem();

            var result = await queries.GetPageAsync(request, cancellationToken);
            return result.ToHttpResult(page => Results.Ok(new CustomerPageResponse(
                page.Items.Select(ToCustomerResponse).ToArray(),
                page.PageNumber, page.PageSize, page.TotalCount, page.TotalPages)));
        })
        .WithName("ListCustomers")
        .Produces<CustomerPageResponse>()
        .ProducesValidationProblem();


        group.MapGet("/{id:guid}", async (
            Guid id, HttpResponse response, ICustomerQueries queries, CancellationToken cancellationToken) =>
        {
            var customer = await queries.GetByIdAsync(id, cancellationToken);
            if (customer is null)
                return CustomerErrors.NotFound.ToProblem();

            response.Headers.ETag = $"\"{customer.Revision:D}\"";
            return Results.Ok(ToCustomerResponse(customer));
        })
        .WithName("GetCustomer")
        .Produces<CustomerResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound);


        group.MapPost("", async (
            CustomerRequest request,
            CreateCustomerHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(ToWriteRequest(request), cancellationToken);
            return result.ToHttpResult(customer =>
                Results.CreatedAtRoute("GetCustomer", new { id = customer.Id }, ToCustomerResponse(customer)));
        })
        .WithName("CreateCustomer")
        .Produces<CustomerResponse>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status409Conflict);


        group.MapPut("/{id:guid}", async (
            Guid id,
            CustomerRequest request,
            HttpRequest httpRequest,
            UpdateCustomerHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (!httpRequest.Headers.TryGetValue(HeaderNames.IfMatch, out var ifMatch))
                return Results.Problem(statusCode: StatusCodes.Status428PreconditionRequired,
                    title: "The If-Match header is required.");

            if (ifMatch.Count != 1 || !TryParseRevision(ifMatch[0], out var revision))
                return Results.Problem(statusCode: StatusCodes.Status400BadRequest,
                    title: "Specify one strong customer ETag in the If-Match header.");

            var result = await handler.HandleAsync(id, revision, ToWriteRequest(request), cancellationToken);
            return result.ToHttpResult(Results.NoContent);
        })
        .WithName("UpdateCustomer")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status412PreconditionFailed)
        .ProducesProblem(StatusCodes.Status428PreconditionRequired);


        group.MapDelete("/{id:guid}", async (Guid id, DeleteCustomerHandler handler, CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, cancellationToken);
            return result.ToHttpResult(Results.NoContent);
        })
        .WithName("DeleteCustomer")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static bool TryParseRevision(string? value, out Guid revision)
    {
        revision = default;
        var tag = value.AsSpan().Trim();
        return tag.Length == 38 && tag[0] == '"' && tag[^1] == '"'
            && Guid.TryParseExact(tag[1..^1], "D", out revision);
    }

    private static CustomerWriteRequest ToWriteRequest(CustomerRequest request) =>
        new(request.CompanyName, request.ContactName, request.Address, request.City,
            request.Region, request.PostalCode, request.Country, request.Phone);

    private static CustomerResponse ToCustomerResponse(CustomerDto customer) =>
        new(customer.Id, customer.CompanyName, customer.ContactName, customer.Address, customer.City,
            customer.Region, customer.PostalCode, customer.Country, customer.Phone);
}
