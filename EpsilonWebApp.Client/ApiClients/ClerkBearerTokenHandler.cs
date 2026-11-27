using EpsilonWebApp.Client.Authentication;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using System.Net.Http.Headers;

namespace EpsilonWebApp.Client.ApiClients;

internal sealed class ClerkBearerTokenHandler(Uri apiBaseAddress, ClerkBrowserInterop clerkInterop) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Omit);

        if (Uri.Compare(request.RequestUri, apiBaseAddress, UriComponents.SchemeAndServer,
                UriFormat.SafeUnescaped, StringComparison.OrdinalIgnoreCase) == 0
            && await clerkInterop.GetActiveSessionTokenAsync(cancellationToken) is { } clerkToken)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clerkToken);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
