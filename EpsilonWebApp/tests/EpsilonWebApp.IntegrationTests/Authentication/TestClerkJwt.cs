using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace EpsilonWebApp.IntegrationTests.Authentication;

internal static class TestClerkJwt
{
    public const string Scheme = "ClerkBearer";
    public const string Issuer = "https://clerk.test";
    public const string Audience = "epsilon-customer-api";
    public const string AuthorizedParty = "https://localhost:7034";
    public const string UserId = "user_test";
    public const string SessionId = "sess_test";

    private const string KeyId = "test-key";
    private static readonly RSAParameters SigningParameters = CreateSigningParameters();

    public static OpenIdConnectConfiguration CreateConfiguration()
    {
        var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
        configuration.SigningKeys.Add(new RsaSecurityKey(new RSAParameters
        {
            Modulus = SigningParameters.Modulus,
            Exponent = SigningParameters.Exponent
        }) { KeyId = KeyId });
        return configuration;
    }

    public static string Create(
        string issuer = Issuer,
        string audience = Audience,
        string? authorizedParty = AuthorizedParty,
        string? subject = UserId,
        string? sessionId = SessionId,
        string? status = null,
        DateTime? notBefore = null,
        DateTime? expires = null,
        bool wrongKey = false)
    {
        var claims = new List<Claim>();
        AddClaim(claims, "azp", authorizedParty);
        AddClaim(claims, "sub", subject);
        AddClaim(claims, "sid", sessionId);
        AddClaim(claims, "sts", status);
        var now = DateTime.UtcNow;
        var signingCredentials = new SigningCredentials(
            new RsaSecurityKey(wrongKey ? CreateSigningParameters() : SigningParameters) { KeyId = KeyId },
            SecurityAlgorithms.RsaSha256);

        var token = new JwtSecurityToken(issuer, audience, claims, notBefore ?? now.AddMinutes(-1),
            expires ?? now.AddMinutes(5), signingCredentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static void Authenticate(HttpClient client) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Create());

    private static void AddClaim(List<Claim> claims, string name, string? value)
    {
        if (value is not null)
            claims.Add(new Claim(name, value));
    }

    private static RSAParameters CreateSigningParameters()
    {
        using var rsa = RSA.Create(2048);
        return rsa.ExportParameters(includePrivateParameters: true);
    }
}
