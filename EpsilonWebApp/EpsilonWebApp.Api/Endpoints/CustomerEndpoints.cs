using EpsilonWebApp.Api.Authentication;
using EpsilonWebApp.Api.Extensions;
using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Customers.CreateCustomer;
using EpsilonWebApp.Application.Customers.DeleteCustomer;
using EpsilonWebApp.Application.Customers.UpdateCustomer;
using EpsilonWebApp.Core.Common;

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
            int pageNumber = PagedRequest.DefaultPageNumber,
            int pageSize = PagedRequest.DefaultPageSize) =>
        {
            var page = await queries.GetPageAsync(new PagedRequest(pageNumber, pageSize), cancellationToken);
            return TypedResults.Ok(page);
        })
        .WithName("ListCustomers");


        group.MapGet("/{id:guid}", async (Guid id, ICustomerQueries queries, CancellationToken cancellationToken) =>
        {
            var customer = await queries.GetByIdAsync(id, cancellationToken);
            return customer is null ? CustomerErrors.NotFound.ToProblem() : Results.Ok(customer);
        })
        .WithName("GetCustomer")
        .Produces<CustomerDto>()
        .ProducesProblem(StatusCodes.Status404NotFound);


        group.MapPost("", async (
            CustomerWriteRequest request,
            CreateCustomerHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(request, cancellationToken);
            return result.ToHttpResult(customer =>
                Results.CreatedAtRoute("GetCustomer", new { id = customer.Id }, customer));
        })
        .WithName("CreateCustomer")
        .Produces<CustomerDto>(StatusCodes.Status201Created)
        .ProducesValidationProblem();


        group.MapPut("/{id:guid}", async (
            Guid id,
            CustomerWriteRequest request,
            UpdateCustomerHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, request, cancellationToken);
            return result.ToHttpResult(Results.NoContent);
        })
        .WithName("UpdateCustomer")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound);


        group.MapDelete("/{id:guid}", async (Guid id, DeleteCustomerHandler handler, CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, cancellationToken);
            return result.ToHttpResult(Results.NoContent);
        })
        .WithName("DeleteCustomer")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
