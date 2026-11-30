using EpsilonWebApp.Application.Customers;
using Microsoft.AspNetCore.Diagnostics;

namespace EpsilonWebApp.Api.Errors;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is DuplicateCustomerException duplicate)
        {
            await TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: duplicate.Message,
                extensions: new Dictionary<string, object?> { ["code"] = "customer.duplicateDetails" }
            ).ExecuteAsync(httpContext);
            return true;
        }

        if (exception is BadHttpRequestException badRequest)
        {
            await TypedResults.Problem(statusCode: badRequest.StatusCode).ExecuteAsync(httpContext);
            return true;
        }

        logger.LogError(exception, "Unhandled exception. TraceId={TraceId}", httpContext.TraceIdentifier);

        await TypedResults.Problem(
            statusCode: StatusCodes.Status500InternalServerError,
            title: "internal.error",
            detail: "An unexpected error occurred.").ExecuteAsync(httpContext);

        return true;
    }
}
