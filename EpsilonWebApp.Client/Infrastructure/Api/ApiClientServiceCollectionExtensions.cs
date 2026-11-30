using EpsilonWebApp.Client.Features.Authentication.Services;
using EpsilonWebApp.Client.Infrastructure.Handlers;
using Refit;

namespace EpsilonWebApp.Client.Infrastructure.Api;

internal static class ApiClientServiceCollectionExtensions
{
    public static void AddApiClients(this IServiceCollection services, Uri apiBaseAddress)
    {
        services.AddTransient<BrowserSessionCookieHandler>();

        services.AddRefitGeneratedClient<IBrowserSessionApi>(ApiClientJsonContext.Default)
            .ConfigureHttpClient(client => client.BaseAddress = apiBaseAddress)
            .AddHttpMessageHandler<BrowserSessionCookieHandler>();

        services.AddRefitGeneratedClient<ICustomerApi>(ApiClientJsonContext.Default)
            .ConfigureHttpClient(client => client.BaseAddress = apiBaseAddress)
            .AddHttpMessageHandler(serviceProvider => new ClerkBearerTokenHandler(
                apiBaseAddress, serviceProvider.GetRequiredService<CookieSessionAuthenticationStateProvider>()));
    }
}
