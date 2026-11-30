using EpsilonWebApp.Client.Infrastructure.Api;
using EpsilonWebApp.Contracts.Authentication;
using Refit;
using System.Net;

namespace EpsilonWebApp.Client.Features.Authentication.Services;

internal sealed class BrowserSessionApiClient(IBrowserSessionApi sessionApi)
{
    public async Task<BrowserSessionResponse?> GetBrowserSessionAsync()
    {
        try
        {
            return await sessionApi.GetSessionAsync()
                ?? throw new InvalidOperationException("The API did not return a session.");
        }
        catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            return null;
        }
    }

    public Task ExchangeClerkTokenAsync(string clerkToken) => sessionApi.ExchangeTokenAsync(clerkToken);

    public async Task SignOutBrowserSessionAsync(string csrfRequestToken)
    {
        try
        {
            await sessionApi.LogoutAsync(csrfRequestToken);
        }
        catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            // The browser session has already ended.
        }
    }
}
