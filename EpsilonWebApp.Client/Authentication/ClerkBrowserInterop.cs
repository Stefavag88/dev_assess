using EpsilonWebApp.Contracts.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace EpsilonWebApp.Client.Authentication;

internal sealed record ClerkSessionIdentity(string UserId, string SessionId, string? PrimaryEmailAddress)
{
    public bool MatchesBrowserSession(BrowserSessionResponse? browserSession) =>
        browserSession is not null && UserId == browserSession.UserId && SessionId == browserSession.SessionId;
}

internal sealed class ClerkBrowserInterop(
    IJSRuntime jsRuntime,
    IConfiguration configuration,
    NavigationManager navigationManager) : IAsyncDisposable
{
    private IJSObjectReference? _clerkModule;

    public async Task<ClerkSessionIdentity?> InitializeAsync(
        DotNetObjectReference<CookieSessionAuthenticationStateProvider> sessionListener)
    {
        var frontendApiUrl = configuration["Clerk:FrontendApiUrl"];
        var publishableKey = configuration["Clerk:PublishableKey"];

        if (string.IsNullOrWhiteSpace(frontendApiUrl) || string.IsNullOrWhiteSpace(publishableKey))
            throw new InvalidOperationException("Clerk frontend configuration is missing.");

        _clerkModule ??= await jsRuntime.InvokeAsync<IJSObjectReference>("import", "./authentication/clerk.js");
        return await _clerkModule.InvokeAsync<ClerkSessionIdentity?>(
            "initialize", frontendApiUrl, publishableKey, sessionListener);
    }

    public ValueTask<ClerkSessionIdentity?> GetActiveSessionAsync() =>
        _clerkModule!.InvokeAsync<ClerkSessionIdentity?>("getSession");

    public ValueTask<string?> GetSessionTokenAsync(ClerkSessionIdentity clerkSession) =>
        _clerkModule!.InvokeAsync<string?>("getToken", clerkSession.SessionId);

    public async ValueTask<string?> GetActiveSessionTokenAsync(CancellationToken cancellationToken)
    {
        if (_clerkModule is not { } clerkModule)
            return null;

        var clerkSession = await clerkModule.InvokeAsync<ClerkSessionIdentity?>("getSession", cancellationToken);
        return clerkSession is null
            ? null
            : await clerkModule.InvokeAsync<string?>("getToken", cancellationToken, clerkSession.SessionId);
    }

    public ValueTask SignOutOfClerkAsync() => _clerkModule!.InvokeVoidAsync("signOut");

    public ValueTask MountSignInWidgetAsync(ElementReference container) =>
        _clerkModule!.InvokeVoidAsync("mountSignIn", container, navigationManager.BaseUri);

    public ValueTask UnmountSignInWidgetAsync() => _clerkModule!.InvokeVoidAsync("unmountSignIn");

    public async ValueTask DisposeAsync()
    {
        if (_clerkModule is not { } clerkModule)
            return;

        _clerkModule = null;

        await clerkModule.InvokeVoidAsync("dispose");
        await clerkModule.DisposeAsync();
    }
}
