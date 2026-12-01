using System.Security.Claims;
using EpsilonWebApp.Api.Authentication;
using EpsilonWebApp.Api.OpenApi;
using EpsilonWebApp.Contracts.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Net.Http.Headers;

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
            .WithResponseHeader("204", HeaderNames.SetCookie, "Sets the browser session cookie.")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/session", GetSessionAsync)
            .RequireAuthorization(AuthSchemes.BrowserSession)
            .WithName("GetBrowserSession")
            .Produces<BrowserSessionResponse>()
            .WithResponseHeader("200", HeaderNames.SetCookie, "Sets the antiforgery cookie when a new one is needed.")
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", LogoutAsync)
            .RequireAuthorization(AuthSchemes.BrowserSession)
            .WithName("LogoutBrowserSession")
            .WithRequiredRequestHeader(BrowserSessionHeaders.Csrf, "The csrfToken from GET /api/auth/session. The browser also sends the matching antiforgery cookie.")
            .Produces(StatusCodes.Status204NoContent)
            .WithResponseHeader("204", HeaderNames.SetCookie, "Expires the browser session cookie.")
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
}
