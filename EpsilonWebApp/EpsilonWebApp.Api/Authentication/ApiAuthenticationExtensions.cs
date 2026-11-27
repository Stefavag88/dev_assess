using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace EpsilonWebApp.Api.Authentication;

internal static class ApiAuthenticationExtensions
{
    public static IServiceCollection AddApiAuthentication(this IServiceCollection services)
    {
        services
            .AddOptions<ClerkOptions>()
            .BindConfiguration(ClerkOptions.SectionName)
            .Validate(options => ClerkOptions.IsHttpsOrigin(options.Issuer),
                "Clerk:Issuer must be the exact HTTPS Clerk Frontend API origin.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Audience),
                "Clerk:Audience is required.")
            .Validate(options => options.AuthorizedParties is { Length: > 0 }
                && options.AuthorizedParties.All(ClerkOptions.IsHttpsOrigin),
                "Clerk:AuthorizedParties must contain at least one exact HTTPS frontend origin.")
            .ValidateOnStart();

        services
            .AddAuthentication()
            .AddJwtBearer(AuthSchemes.ClerkBearer, _ => { })
            .AddCookie(AuthSchemes.BrowserSession, ConfigureBrowserSession);

        services
            .AddOptions<JwtBearerOptions>(AuthSchemes.ClerkBearer)
            .Configure<IOptions<ClerkOptions>>((options, configuredClerk) =>
                ConfigureBearer(options, configuredClerk.Value))
            .PostConfigure<IOptions<ClerkOptions>>((options, configuredClerk) =>
            {
                var clerk = configuredClerk.Value;
                if (!clerk.UseDirectJwks)
                    return;

                // JwtBearer creates the backchannel before this post-configuration runs.
                options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
                    $"{clerk.Issuer}/.well-known/jwks.json",
                    new ClerkJwksConfigurationRetriever(clerk.Issuer),
                    new HttpDocumentRetriever(options.Backchannel!) { RequireHttps = true });
            });

        services
            .AddAuthorizationBuilder()
            .AddPolicy(AuthSchemes.ClerkBearer, policy => policy
                .AddAuthenticationSchemes(AuthSchemes.ClerkBearer)
                .RequireAuthenticatedUser())
            .AddPolicy(AuthSchemes.BrowserSession, policy => policy
                .AddAuthenticationSchemes(AuthSchemes.BrowserSession)
                .RequireAuthenticatedUser());

        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-Epsilon-CSRF";
            options.SuppressReadingTokenFromFormBody = true;
            options.Cookie.Name = "__Host-Epsilon.Antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Path = "/";
        });

        return services;
    }

    private static void ConfigureBrowserSession(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = "__Host-Epsilon.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Path = "/";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(15);
        options.SlidingExpiration = false;

        options.Events.OnRedirectToLogin = context => WriteCookieStatus(context.Response, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = context => WriteCookieStatus(context.Response, StatusCodes.Status403Forbidden);
    }

    private static Task WriteCookieStatus(HttpResponse response, int statusCode)
    {
        response.Headers.CacheControl = "no-store";
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }

    private static void ConfigureBearer(JwtBearerOptions options, ClerkOptions clerk)
    {
        options.Authority = clerk.Issuer;
        options.RequireHttpsMetadata = true;
        options.BackchannelTimeout = TimeSpan.FromSeconds(10);
        options.BackchannelHttpHandler = new HttpClientHandler { AllowAutoRedirect = false };
        options.RefreshOnIssuerKeyNotFound = true;
        options.IncludeErrorDetails = false;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = clerk.Issuer,
            ValidAudience = clerk.Audience,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ValidateIssuer = true,
            ValidateAudience = true,
            IgnoreTrailingSlashWhenValidatingAudience = false,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(5)
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                var principal = context.Principal;
                var authorizedParty = principal?.FindFirst("azp")?.Value;
                var sessionStatus = principal?.FindFirst("sts")?.Value;
                if (context.SecurityToken.Issuer != clerk.Issuer
                    || string.IsNullOrWhiteSpace(principal?.FindFirst("sub")?.Value)
                    || string.IsNullOrWhiteSpace(principal?.FindFirst("sid")?.Value)
                    || !clerk.AuthorizedParties.Contains(authorizedParty, StringComparer.Ordinal)
                    || sessionStatus is not (null or "active"))
                {
                    context.Fail("Invalid Clerk session claims.");
                }

                return Task.CompletedTask;
            }
        };
    }
}
