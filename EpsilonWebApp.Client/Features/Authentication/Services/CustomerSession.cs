namespace EpsilonWebApp.Client.Features.Authentication.Services;

public sealed class CustomerSession
{
    private readonly CancellationTokenSource _lifetime = new();

    internal CustomerSession(string sessionId)
    {
        SessionId = sessionId;
        Ended = _lifetime.Token;
    }

    internal string SessionId { get; }
    internal CancellationToken Ended { get; }

    internal void End()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
