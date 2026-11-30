using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace EpsilonWebApp.Client.Infrastructure.Handlers;

internal sealed class BrowserSessionCookieHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        return base.SendAsync(request, cancellationToken);
    }
}
