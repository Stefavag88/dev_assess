using EpsilonWebApp.Client;
using EpsilonWebApp.Client.ApiClients;
using EpsilonWebApp.Client.Authentication;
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
builder.Services.AddSingleton<ClerkBrowserInterop>();
builder.Services.AddScoped<BrowserSessionApiClient>();
builder.Services.AddScoped<CookieSessionAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(services =>
    services.GetRequiredService<CookieSessionAuthenticationStateProvider>());

await builder.Build().RunAsync();
