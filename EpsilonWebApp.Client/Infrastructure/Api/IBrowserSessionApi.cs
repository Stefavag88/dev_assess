using EpsilonWebApp.Contracts.Authentication;
using Refit;

namespace EpsilonWebApp.Client.Infrastructure.Api;

internal interface IBrowserSessionApi
{
    [Get("/api/auth/session")]
    Task<BrowserSessionResponse?> GetSessionAsync();

    [Post("/api/auth/exchange")]
    Task ExchangeTokenAsync([Authorize("Bearer")] string clerkToken);

    [Post("/api/auth/logout")]
    Task LogoutAsync([Header(BrowserSessionHeaders.Csrf)] string csrfRequestToken);
}
