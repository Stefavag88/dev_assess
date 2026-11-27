using System.Security.Claims;
using EpsilonWebApp.Api.Authentication;
using Microsoft.AspNetCore.Antiforgery;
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

        group.MapGet("/session", GetSessionAsync)
            .RequireAuthorization(AuthSchemes.BrowserSession)
            .WithName("GetBrowserSession")
            .Produces<BrowserSessionResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", LogoutAsync)
            .RequireAuthorization(AuthSchemes.BrowserSession)
            .WithName("LogoutBrowserSession")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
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

    private static async Task<IResult> GetSessionAsync(HttpContext context, IAntiforgery antiforgery)
    {
        var ticket = (await context.AuthenticateAsync(AuthSchemes.BrowserSession)).Ticket;
        IResult response = Results.Unauthorized();
        if (ticket is not null
            && ticket.Properties.ExpiresUtc is { } expiresAt
            && ticket.Principal.FindFirstValue(ClaimTypes.NameIdentifier) is { } userId
            && ticket.Principal.FindFirstValue("sid") is { } sessionId)
        {
            var csrfToken = antiforgery.GetAndStoreTokens(context).RequestToken!;
            response = TypedResults.Ok(new BrowserSessionResponse(userId, sessionId, expiresAt, csrfToken));
        }

        context.Response.Headers.CacheControl = "no-store";
        return response;
    }

    private static async Task<IResult> LogoutAsync(HttpContext context, IAntiforgery antiforgery)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!await antiforgery.IsRequestValidAsync(context))
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid antiforgery token.");

        await context.SignOutAsync(AuthSchemes.BrowserSession);
        return TypedResults.NoContent();
    }

    private sealed record BrowserSessionResponse(
        string UserId, string SessionId, DateTimeOffset ExpiresAtUtc, string CsrfToken);
}
