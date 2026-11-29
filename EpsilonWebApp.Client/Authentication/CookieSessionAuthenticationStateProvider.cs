using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using Refit;
using System.Net;
using System.Security.Claims;
using System.Text.Json;

namespace EpsilonWebApp.Client.Authentication;

internal sealed class CookieSessionAuthenticationStateProvider(
    ClerkBrowserInterop clerkInterop, BrowserSessionApiClient browserSessionApi)
    : AuthenticationStateProvider, IDisposable
{
    private readonly SemaphoreSlim _sessionOperationLock = new(1);
    private AuthenticationState _authenticationState = new(new ClaimsPrincipal(new ClaimsIdentity()));
    private DotNetObjectReference<CookieSessionAuthenticationStateProvider>? _clerkSessionListener;
    private BrowserSessionResponse? _browserSession;
    private bool _isClerkInitialized;
    private bool _hasActiveClerkSession;
    private bool _isSignOutPending;

    public event Action? AuthenticationStatusChanged;
    public bool HasBrowserSession => _browserSession is not null;
    public bool IsAuthenticationInProgress { get; private set; }
    public string? AuthenticationErrorMessage { get; private set; }
    public bool CanShowClerkSignIn => _isClerkInitialized && !_hasActiveClerkSession
        && !_isSignOutPending && !HasBrowserSession && AuthenticationErrorMessage is null;
    public bool IsAuthenticationLoading => IsAuthenticationInProgress
        || (!HasBrowserSession && !CanShowClerkSignIn && AuthenticationErrorMessage is null);

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(_authenticationState);

    public Task RestoreBrowserSessionAsync() => RunSessionOperationAsync(async () =>
    {
        var browserSession = await browserSessionApi.GetBrowserSessionAsync();

        if (!_isClerkInitialized)
            SetBrowserSession(browserSession);

        await SynchronizeBrowserSessionAsync(await GetOrInitializeClerkSessionAsync(), browserSession);
    }, skipWhenSignOutPending: true);

    [JSInvokable]
    public Task OnClerkSessionChanged() =>
        RunSessionOperationAsync(async () =>
            await SynchronizeBrowserSessionAsync(await GetOrInitializeClerkSessionAsync(), _browserSession),
            skipWhenSignOutPending: true);

    public Task RetryAuthenticationAsync() =>
        _isSignOutPending ? SignOutAsync() : RestoreBrowserSessionAsync();

    public Task SignOutAsync() => RunSessionOperationAsync(async () =>
    {
        _isSignOutPending = true;
        SetBrowserSession(null);

        try
        {
            var browserSession = await browserSessionApi.GetBrowserSessionAsync();

            if (browserSession is not null)
                await browserSessionApi.SignOutBrowserSessionAsync(browserSession.CsrfToken);
        }
        finally
        {
            if (await GetOrInitializeClerkSessionAsync() is not null)
                await clerkInterop.SignOutOfClerkAsync();
        }

        _hasActiveClerkSession = false;
        _isSignOutPending = false;
    });

    public void Dispose() => _clerkSessionListener?.Dispose();

    private async Task<ClerkSessionIdentity?> GetOrInitializeClerkSessionAsync()
    {
        if (_isClerkInitialized)
            return await clerkInterop.GetActiveSessionAsync();

        _clerkSessionListener ??= DotNetObjectReference.Create(this);
        var clerkSession = await clerkInterop.InitializeAsync(_clerkSessionListener);

        _isClerkInitialized = true;

        return clerkSession;
    }

    private async Task SynchronizeBrowserSessionAsync(ClerkSessionIdentity? clerkSession, BrowserSessionResponse? browserSession)
    {
        _hasActiveClerkSession = clerkSession is not null;

        if (clerkSession is null)
        {
            SetBrowserSession(null);

            if (browserSession is not null)
                await browserSessionApi.SignOutBrowserSessionAsync(browserSession.CsrfToken);

            return;
        }

        if (browserSession is not null && clerkSession.MatchesBrowserSession(browserSession)
            && browserSession.ExpiresAtUtc > DateTimeOffset.UtcNow)
        {
            SetBrowserSession(browserSession, clerkSession.PrimaryEmailAddress);
            return;
        }

        SetBrowserSession(null);
        var clerkToken = await clerkInterop.GetSessionTokenAsync(clerkSession);

        if (clerkToken is null)
        {
            if ((await clerkInterop.GetActiveSessionAsync())?.SessionId == clerkSession.SessionId)
                throw new InvalidOperationException("The Clerk session token was unavailable.");

            return;
        }

        await browserSessionApi.ExchangeClerkTokenAsync(clerkToken);
        var restoredBrowserSession = await browserSessionApi.GetBrowserSessionAsync();

        if (!clerkSession.MatchesBrowserSession(restoredBrowserSession))
            throw new InvalidOperationException("The browser did not restore the exchanged session.");

        var activeClerkSession = await clerkInterop.GetActiveSessionAsync();
        if (activeClerkSession is not null && activeClerkSession.MatchesBrowserSession(restoredBrowserSession))
            SetBrowserSession(restoredBrowserSession, activeClerkSession.PrimaryEmailAddress);
    }

    private async Task RunSessionOperationAsync(Func<Task> sessionOperation, bool skipWhenSignOutPending = false)
    {
        await _sessionOperationLock.WaitAsync();

        if (skipWhenSignOutPending && _isSignOutPending)
        {
            _sessionOperationLock.Release();
            return;
        }

        try
        {
            IsAuthenticationInProgress = true;
            AuthenticationErrorMessage = null;
            AuthenticationStatusChanged?.Invoke();
            await sessionOperation();
        }
        catch (ApiException exception) when (exception.StatusCode == HttpStatusCode.Unauthorized)
        {
            AuthenticationErrorMessage = "The API rejected the Clerk session. Check the session token audience and the frontend origin.";
        }
        catch (Exception exception) when (exception is ApiExceptionBase or HttpRequestException or JSException
            or InvalidOperationException or JsonException or TaskCanceledException)
        {
            AuthenticationErrorMessage = _isSignOutPending
                ? "Sign-out could not finish. Try again."
                : "Authentication is temporarily unavailable. Try again.";
        }
        finally
        {
            IsAuthenticationInProgress = false;
            _sessionOperationLock.Release();
            AuthenticationStatusChanged?.Invoke();
        }
    }

    private void SetBrowserSession(BrowserSessionResponse? browserSession, string? emailAddress = null)
    {
        if (browserSession is null || string.IsNullOrWhiteSpace(emailAddress))
            emailAddress = null;

        if (_browserSession == browserSession && _authenticationState.User.FindFirst(ClaimTypes.Email)?.Value == emailAddress)
            return;

        _browserSession = browserSession;
        var identity = browserSession is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, browserSession.UserId)], "BrowserSession");

        if (emailAddress is not null)
            identity.AddClaim(new Claim(ClaimTypes.Email, emailAddress));

        _authenticationState = new AuthenticationState(new ClaimsPrincipal(identity));
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }
}
