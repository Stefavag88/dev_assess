namespace EpsilonWebApp.Contracts.Authentication;

public sealed record BrowserSessionResponse(
    string UserId,
    string SessionId,
    DateTimeOffset ExpiresAtUtc,
    string CsrfToken);
