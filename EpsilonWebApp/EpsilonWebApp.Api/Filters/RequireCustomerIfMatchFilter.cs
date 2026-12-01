using Microsoft.Net.Http.Headers;

namespace EpsilonWebApp.Api.Filters;

internal sealed class RequireCustomerIfMatchFilter : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        if (!httpContext.Request.Headers.TryGetValue(HeaderNames.IfMatch, out var ifMatch))
            return ValueTask.FromResult<object?>(Results.Problem(
                statusCode: StatusCodes.Status428PreconditionRequired,
                title: "The If-Match header is required."));

        if (ifMatch.Count != 1 || !TryParseRevision(ifMatch[0], out var revision))
            return ValueTask.FromResult<object?>(Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Specify one strong customer ETag in the If-Match header."));

        httpContext.Features.Set(new CustomerIfMatchFeature(revision));
        return next(context);
    }

    private static bool TryParseRevision(string? value, out Guid? revision)
    {
        revision = null;
        var tag = value.AsSpan().Trim();
        if (tag.Length != 38 || tag[0] != '"' || tag[^1] != '"'
            || !Guid.TryParseExact(tag[1..^1], "D", out var parsed))
            return false;

        // Only the exact text emitted by GET can match a strong ETag.
        if (tag[1..^1].SequenceEqual(parsed.ToString("D")))
            revision = parsed;

        return true;
    }
}

internal sealed record CustomerIfMatchFeature(Guid? Revision);
