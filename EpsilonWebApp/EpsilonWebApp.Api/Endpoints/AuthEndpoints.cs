using System.Security.Claims;
using EpsilonWebApp.Api.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EpsilonWebApp.Api.Endpoints;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth").WithTags("Authentication");

        group.MapPost("/exchange", (Delegate)ExchangeAsync)
            .RequireAuthorization(AuthSchemes.ClerkBearer)
            .WithName("ExchangeClerkSession")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<NoContent> ExchangeAsync(HttpContext context)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, context.User.FindFirstValue("sub")!),
            new Claim("sid", context.User.FindFirstValue("sid")!)
        ], AuthSchemes.BrowserSession);

        await context.SignInAsync(AuthSchemes.BrowserSession, new ClaimsPrincipal(identity));
        return TypedResults.NoContent();
    }
}
