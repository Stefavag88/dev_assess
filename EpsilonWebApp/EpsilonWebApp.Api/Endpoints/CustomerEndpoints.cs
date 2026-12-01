using EpsilonWebApp.Api.Authentication;
using EpsilonWebApp.Api.Extensions;
using EpsilonWebApp.Api.Filters;
using EpsilonWebApp.Api.OpenApi;
using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Customers.CreateCustomer;
using EpsilonWebApp.Application.Customers.DeleteCustomer;
using EpsilonWebApp.Application.Customers.UpdateCustomer;
using EpsilonWebApp.Contracts.Common;
using EpsilonWebApp.Contracts.Customers;
using EpsilonWebApp.Core.Customers;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace EpsilonWebApp.Api.Endpoints;

public static class CustomerEndpoints
{
    public static void MapCustomerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/customers")
            .WithTags("Customers")
            .RequireAuthorization(AuthSchemes.ClerkBearer)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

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
        .WithDescription("Returns a page of customers. Repeat the sort parameter for multiple sort keys, using field:asc or field:desc for each value.")
        .Produces<CustomerPageResponse>()
        .ProducesValidationProblem()
        .WithBadRequestProblemVariants("The paging or sorting parameters are invalid.");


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
        .WithResponseHeader("200", HeaderNames.ETag, "The current revision as a strong ETag. Send it unchanged in If-Match when updating.")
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
        .WithResponseHeader("201", HeaderNames.Location, "URL of the newly created customer.")
        .ProducesValidationProblem()
        .WithBadRequestProblemVariants("The request body is malformed or contains invalid customer fields.")
        .ProducesProblem(StatusCodes.Status409Conflict);


        group.MapPut("/{id:guid}", async (
            Guid id,
            CustomerRequest request,
            HttpContext httpContext,
            UpdateCustomerHandler handler,
            CancellationToken cancellationToken) =>
        {
            var revision = httpContext.Features.GetRequiredFeature<CustomerIfMatchFeature>().Revision;
            var result = await handler.HandleAsync(id, revision, ToWriteRequest(request), cancellationToken);
            return result.ToHttpResult(Results.NoContent);
        })
        .WithName("UpdateCustomer")
        .AddEndpointFilter<RequireCustomerIfMatchFilter>()
        .WithRequiredRequestHeader(HeaderNames.IfMatch, "One strong ETag from GET /api/customers/{id}. A stale tag returns 412.")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesValidationProblem()
        .WithBadRequestProblemVariants("The request body is invalid or If-Match is not a single strong customer ETag.")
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

    private static CustomerWriteRequest ToWriteRequest(CustomerRequest request) =>
        new(request.CompanyName, request.ContactName, request.Address, request.City,
            request.Region, request.PostalCode, request.Country, request.Phone);

    private static CustomerResponse ToCustomerResponse(CustomerDto customer) =>
        new(customer.Id, customer.CompanyName, customer.ContactName, customer.Address, customer.City,
            customer.Region, customer.PostalCode, customer.Country, customer.Phone);
}
