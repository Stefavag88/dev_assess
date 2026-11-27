using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Customers.CreateCustomer;
using EpsilonWebApp.Application.Customers.DeleteCustomer;
using EpsilonWebApp.Application.Customers.UpdateCustomer;
using EpsilonWebApp.Core.Common;
using EpsilonWebApp.Core.Result;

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
        })
        .WithName("ListCustomers");


        group.MapGet("/{id:guid}", async (Guid id, ICustomerQueries queries, CancellationToken cancellationToken) =>
        {
            var customer = await queries.GetByIdAsync(id, cancellationToken);
            return customer is null ? CustomerNotFound(CustomerErrors.NotFound) : Results.Ok(customer);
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
            if (!result.IsSuccess)
            {
                var error = result.Error!;
                return Results.ValidationProblem(
                    new Dictionary<string, string[]>(error.ValidationErrors!),
                    extensions: new Dictionary<string, object?> { ["code"] = error.Code });
            }

            var customer = result.Value!;
            return Results.CreatedAtRoute("GetCustomer", new { id = customer.Id }, customer);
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
            return result.IsSuccess ? Results.NoContent() : CustomerNotFound(result.Error!);
        })
        .WithName("UpdateCustomer")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound);


        group.MapDelete("/{id:guid}", async (Guid id, DeleteCustomerHandler handler, CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, cancellationToken);
            return result.IsSuccess ? Results.NoContent() : CustomerNotFound(result.Error!);
        })
        .WithName("DeleteCustomer")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static IResult CustomerNotFound(AppError error) =>
        Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Customer not found.",
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
}
