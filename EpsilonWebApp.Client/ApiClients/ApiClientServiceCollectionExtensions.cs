using EpsilonWebApp.Client.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace EpsilonWebApp.Client.ApiClients;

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
                apiBaseAddress, serviceProvider.GetRequiredService<ClerkBrowserInterop>()));
    }
}
