using EpsilonWebApp.Client;
using EpsilonWebApp.Client.Infrastructure.Api;
using EpsilonWebApp.Client.Features.Authentication.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddMudServices();
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddApiClients(new Uri(builder.Configuration["Api:BaseUrl"] ?? builder.HostEnvironment.BaseAddress));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ClerkBrowserInterop>();
builder.Services.AddSingleton<BrowserSessionApiClient>();
builder.Services.AddSingleton<CookieSessionAuthenticationStateProvider>();
builder.Services.AddSingleton<AuthenticationStateProvider>(services =>
    services.GetRequiredService<CookieSessionAuthenticationStateProvider>());

await builder.Build().RunAsync();
