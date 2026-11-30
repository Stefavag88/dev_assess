using EpsilonWebApp.Contracts.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using Refit;
using System.Net;
using System.Security.Claims;
using System.Text.Json;

namespace EpsilonWebApp.Client.Features.Authentication.Services;

internal sealed class CookieSessionAuthenticationStateProvider(
    ClerkBrowserInterop clerkInterop,
    BrowserSessionApiClient browserSessionApi,
    TimeProvider timeProvider) : AuthenticationStateProvider, IDisposable
{
    private readonly SemaphoreSlim _sessionOperationLock = new(1);
    private AuthenticationState _authenticationState = new(new ClaimsPrincipal(new ClaimsIdentity()));
    private DotNetObjectReference<CookieSessionAuthenticationStateProvider>? _clerkSessionListener;
    private BrowserSessionResponse? _browserSession;
    private CancellationTokenSource? _expiryTimer;
    private bool _isClerkInitialized;
    private bool _hasActiveClerkSession;
    private bool _isSignOutPending;
    private bool _disposed;

    public event Action? AuthenticationStatusChanged;
    public bool HasBrowserSession => _browserSession is not null;
    public CustomerSession? CurrentCustomerSession { get; private set; }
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
        await SynchronizeBrowserSessionAsync(await GetOrInitializeClerkSessionAsync(), browserSession);
    }, skipWhenSignOutPending: true);

    [JSInvokable]
    public Task OnClerkSessionChanged() =>
        RunSessionOperationAsync(async () =>
            await SynchronizeBrowserSessionAsync(await GetOrInitializeClerkSessionAsync(), _browserSession),
            skipWhenSignOutPending: true);

    public Task RetryAuthenticationAsync() =>
        _isSignOutPending ? SignOutAsync() : RestoreBrowserSessionAsync();

    public async ValueTask<string?> GetCustomerTokenAsync(CustomerSession session, CancellationToken cancellationToken)
    {
        if (CurrentCustomerSession != session)
            return null;

        if (_browserSession?.ExpiresAtUtc <= timeProvider.GetUtcNow())
            await RefreshExpiredSessionAsync(session);

        cancellationToken.ThrowIfCancellationRequested();
        if (CurrentCustomerSession != session)
            return null;

        var clerkToken = await clerkInterop.GetSessionTokenAsync(session.SessionId, cancellationToken);
        if (clerkToken is null && CurrentCustomerSession == session)
            await OnClerkSessionChanged();

        return CurrentCustomerSession == session && _browserSession?.ExpiresAtUtc > timeProvider.GetUtcNow()
            ? clerkToken
            : null;
    }

    public Task SignOutAsync()
    {
        _isSignOutPending = true;
        SetBrowserSession(null);

        return RunSessionOperationAsync(async () =>
        {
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
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        CancelExpiryTimer();
        var endedSession = CurrentCustomerSession;
        CurrentCustomerSession = null;
        endedSession?.End();
        _clerkSessionListener?.Dispose();
        _clerkSessionListener = null;
    }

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

        var matches = clerkSession.MatchesBrowserSession(browserSession);
        if (matches && browserSession!.ExpiresAtUtc > timeProvider.GetUtcNow())
        {
            SetBrowserSession(browserSession, clerkSession.PrimaryEmailAddress);
            return;
        }

        // A cookie renewal for the same Clerk session keeps existing customer views bound to that session.
        if (!matches)
            SetBrowserSession(null);

        var clerkToken = await clerkInterop.GetSessionTokenAsync(clerkSession.SessionId);

        if (clerkToken is null)
        {
            if ((await clerkInterop.GetActiveSessionAsync())?.SessionId == clerkSession.SessionId)
                throw new InvalidOperationException("The Clerk session token was unavailable.");

            return;
        }

        await browserSessionApi.ExchangeClerkTokenAsync(clerkToken);
        var restoredBrowserSession = await browserSessionApi.GetBrowserSessionAsync();

        if (!clerkSession.MatchesBrowserSession(restoredBrowserSession)
            || restoredBrowserSession!.ExpiresAtUtc <= timeProvider.GetUtcNow())
            throw new InvalidOperationException("The browser did not restore the exchanged session.");

        var activeClerkSession = await clerkInterop.GetActiveSessionAsync();
        if (activeClerkSession is not null && activeClerkSession.MatchesBrowserSession(restoredBrowserSession))
            SetBrowserSession(restoredBrowserSession, activeClerkSession.PrimaryEmailAddress);
        else
            SetBrowserSession(null);
    }

    private Task RefreshExpiredSessionAsync(CustomerSession session) => RunSessionOperationAsync(async () =>
    {
        if (CurrentCustomerSession != session || _browserSession is not { } browserSession
            || browserSession.ExpiresAtUtc > timeProvider.GetUtcNow())
            return;

        await SynchronizeBrowserSessionAsync(await GetOrInitializeClerkSessionAsync(), browserSession);
    }, skipWhenSignOutPending: true);

    private async Task RefreshAtExpiryAsync(CustomerSession session, DateTimeOffset expiresAtUtc, CancellationToken cancellationToken)
    {
        var delay = expiresAtUtc - timeProvider.GetUtcNow();
        if (delay > TimeSpan.Zero)
        {
            try
            {
                await Task.Delay(delay, timeProvider, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
        }

        if (!cancellationToken.IsCancellationRequested)
            await RefreshExpiredSessionAsync(session);
    }

    private void CancelExpiryTimer()
    {
        _expiryTimer?.Cancel();
        _expiryTimer?.Dispose();
        _expiryTimer = null;
    }

    private async Task RunSessionOperationAsync(Func<Task> sessionOperation, bool skipWhenSignOutPending = false)
    {
        await _sessionOperationLock.WaitAsync();

        if (_disposed || (skipWhenSignOutPending && _isSignOutPending))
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
            or InvalidOperationException or JsonException or OperationCanceledException)
        {
            AuthenticationErrorMessage = _isSignOutPending
                ? "Sign-out could not finish. Try again."
                : "Authentication is temporarily unavailable. Try again.";
        }
        finally
        {
            if (_browserSession?.ExpiresAtUtc <= timeProvider.GetUtcNow())
                SetBrowserSession(null);

            IsAuthenticationInProgress = false;
            _sessionOperationLock.Release();
            AuthenticationStatusChanged?.Invoke();
        }
    }

    private void SetBrowserSession(BrowserSessionResponse? browserSession, string? emailAddress = null)
    {
        if (_disposed || (_isSignOutPending && browserSession is not null))
            return;

        if (browserSession is null || string.IsNullOrWhiteSpace(emailAddress))
            emailAddress = null;

        if (_browserSession == browserSession && _authenticationState.User.FindFirst(ClaimTypes.Email)?.Value == emailAddress)
            return;

        if (_browserSession?.SessionId != browserSession?.SessionId || _browserSession?.UserId != browserSession?.UserId)
        {
            var endedSession = CurrentCustomerSession;
            CurrentCustomerSession = browserSession is null ? null : new CustomerSession(browserSession.SessionId);
            endedSession?.End();
        }

        _browserSession = browserSession;
        CancelExpiryTimer();
        if (browserSession is not null && CurrentCustomerSession is { } session)
        {
            _expiryTimer = new CancellationTokenSource();
            _ = RefreshAtExpiryAsync(session, browserSession.ExpiresAtUtc, _expiryTimer.Token);
        }

        var identity = browserSession is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, browserSession.UserId)], "BrowserSession");

        if (emailAddress is not null)
            identity.AddClaim(new Claim(ClaimTypes.Email, emailAddress));

        _authenticationState = new AuthenticationState(new ClaimsPrincipal(identity));
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }
}
