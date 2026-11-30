using EpsilonWebApp.Api.Authentication;
using EpsilonWebApp.Api.Extensions;
using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Customers.CreateCustomer;
using EpsilonWebApp.Application.Customers.DeleteCustomer;
using EpsilonWebApp.Application.Customers.UpdateCustomer;
using EpsilonWebApp.Contracts.Common;
using EpsilonWebApp.Contracts.Customers;
using Microsoft.AspNetCore.Mvc;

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
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["sort"] = ["Specify a field followed by :asc or :desc for each sort option."]
                });
            }

            var result = await queries.GetPageAsync(request, cancellationToken);
            return result.ToHttpResult(page => Results.Ok(new CustomerPageResponse(
                page.Items.Select(ToCustomerResponse).ToArray(),
                page.PageNumber, page.PageSize, page.TotalCount, page.TotalPages)));
        })
        .WithName("ListCustomers")
        .Produces<CustomerPageResponse>()
        .ProducesValidationProblem();


        group.MapGet("/{id:guid}", async (Guid id, ICustomerQueries queries, CancellationToken cancellationToken) =>
        {
            var customer = await queries.GetByIdAsync(id, cancellationToken);
            return customer is null ? CustomerErrors.NotFound.ToProblem() : Results.Ok(ToCustomerResponse(customer));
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
            UpdateCustomerHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, ToWriteRequest(request), cancellationToken);
            return result.ToHttpResult(Results.NoContent);
        })
        .WithName("UpdateCustomer")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);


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
