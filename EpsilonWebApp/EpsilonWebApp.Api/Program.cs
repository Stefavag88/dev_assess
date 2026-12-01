using EpsilonWebApp.Api.Authentication;
using EpsilonWebApp.Api.Endpoints;
using EpsilonWebApp.Api.Extensions;
using EpsilonWebApp.Api.OpenApi;
using EpsilonWebApp.Application;
using EpsilonWebApp.Infrastructure;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiProblemDetails();
builder.Services.AddValidation();
builder.Services.AddApiAuthentication();
builder.Services.AddApiOpenApi();
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestMethod
        | HttpLoggingFields.RequestPath
        | HttpLoggingFields.ResponseStatusCode
        | HttpLoggingFields.Duration;
    options.CombineLogs = true;
});

builder.Services.AddCors();
builder.Services.AddOptions<CorsOptions>().Configure<IConfiguration>((options, configuration) =>
{
    var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithExposedHeaders(HeaderNames.ETag)
        .AllowCredentials());
});

builder.Services.AddApplicationDependencies();
builder.Services.AddInfrastructureDependencies(builder.Configuration, seedDemoCustomers: builder.Environment.IsDevelopment());

var app = builder.Build();

app.UseHttpLogging();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapCustomerEndpoints();
app.MapAuthEndpoints();

app.Run();

public partial class Program;
