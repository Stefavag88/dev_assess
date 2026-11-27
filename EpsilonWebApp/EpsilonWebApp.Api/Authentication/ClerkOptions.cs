namespace EpsilonWebApp.Api.Authentication;

internal sealed class ClerkOptions
{
    public const string SectionName = "Clerk";

    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string[] AuthorizedParties { get; init; } = [];
    public bool UseDirectJwks { get; init; }

    public static bool IsHttpsOrigin(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.Host.Length > 0
        && uri.UserInfo.Length == 0
        && string.Equals(value, uri.GetLeftPart(UriPartial.Authority), StringComparison.Ordinal);
}
