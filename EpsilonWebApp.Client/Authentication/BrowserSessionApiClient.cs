using Microsoft.AspNetCore.Components.WebAssembly.Http;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace EpsilonWebApp.Client.Authentication;

internal sealed record BrowserSessionResponse(string UserId, string SessionId, DateTimeOffset ExpiresAtUtc, string CsrfToken);

internal sealed class BrowserSessionApiClient(HttpClient httpClient)
{
    public async Task<BrowserSessionResponse?> GetBrowserSessionAsync()
    {
        using var request = CreateCookieRequest(HttpMethod.Get, "api/auth/session");
        using var response = await httpClient.SendAsync(request);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<BrowserSessionResponse>()
            ?? throw new InvalidOperationException("The API did not return a session.");
    }

    public async Task ExchangeClerkTokenAsync(string clerkToken)
    {
        using var request = CreateCookieRequest(HttpMethod.Post, "api/auth/exchange");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", clerkToken);

        using var response = await httpClient.SendAsync(request);

        response.EnsureSuccessStatusCode();
    }

    public async Task SignOutBrowserSessionAsync(string csrfRequestToken)
    {
        using var request = CreateCookieRequest(HttpMethod.Post, "api/auth/logout");
        request.Headers.Add("X-Epsilon-CSRF", csrfRequestToken);

        using var response = await httpClient.SendAsync(request);

        if (response.StatusCode != HttpStatusCode.Unauthorized)
            response.EnsureSuccessStatusCode();
    }

    private static HttpRequestMessage CreateCookieRequest(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);

        return request;
    }
}
