using EpsilonWebApp.Client.Features.Authentication.Services;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using System.Net;
using System.Net.Http.Headers;

namespace EpsilonWebApp.Client.Infrastructure.Handlers;

internal sealed class ClerkBearerTokenHandler(Uri apiBaseAddress, CookieSessionAuthenticationStateProvider authentication)
    : DelegatingHandler
{
    internal const string CustomerSessionOptionName = "Epsilon.CustomerSession";
    private static readonly HttpRequestOptionsKey<CustomerSession> CustomerSessionOption = new(CustomerSessionOptionName);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Omit);

        if (Uri.Compare(request.RequestUri, apiBaseAddress, UriComponents.SchemeAndServer,
                UriFormat.SafeUnescaped, StringComparison.OrdinalIgnoreCase) != 0
            || !request.Options.TryGetValue(CustomerSessionOption, out var session)
            || session.Ended.IsCancellationRequested)
            return new HttpResponseMessage(HttpStatusCode.Unauthorized) { RequestMessage = request };

        using var requestLifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, session.Ended);
        var requestToken = requestLifetime.Token;
        var clerkToken = await authentication.GetCustomerTokenAsync(session, requestToken);
        requestToken.ThrowIfCancellationRequested();

        if (clerkToken is null)
            return new HttpResponseMessage(HttpStatusCode.Unauthorized) { RequestMessage = request };

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clerkToken);

        var response = await base.SendAsync(request, requestToken);
        if (!requestToken.IsCancellationRequested)
            return response;

        response.Dispose();

        throw new OperationCanceledException(requestToken);
    }
}
