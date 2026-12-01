using EpsilonWebApp.Api.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace EpsilonWebApp.Api.OpenApi;

internal static class ApiOpenApiExtensions
{
    public static IServiceCollection AddApiOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(options =>
        {
            options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;

            options.AddDocumentTransformer((document, context, _) =>
            {
                var sessionCookie = context.ApplicationServices
                    .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                    .Get(AuthSchemes.BrowserSession).Cookie.Name;

                document.Info.Title = "Epsilon Customer API";
                document.Info.Description = "Customer management and browser-session endpoints.";
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[AuthSchemes.ClerkBearer] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "A Clerk session token issued for the customer API."
                };
                document.Components.SecuritySchemes[AuthSchemes.BrowserSession] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Cookie,
                    Name = sessionCookie,
                    Description = "The browser session cookie issued by the Clerk token exchange."
                };
                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                if (metadata.OfType<IAllowAnonymous>().Any())
                    return Task.CompletedTask;

                var policies = metadata.OfType<IAuthorizeData>()
                    .Select(requirement => requirement.Policy)
                    .Distinct();

                var security = new OpenApiSecurityRequirement();
                foreach (var policy in policies)
                {
                    if (policy is AuthSchemes.ClerkBearer or AuthSchemes.BrowserSession)
                        security.Add(new OpenApiSecuritySchemeReference(policy, context.Document), []);
                }

                if (security.Count > 0)
                {
                    operation.Security ??= [];
                    operation.Security.Add(security);
                }

                return Task.CompletedTask;
            });
        });

    public static RouteHandlerBuilder WithRequiredRequestHeader(
        this RouteHandlerBuilder endpoint, string name, string description) =>
        endpoint.AddOpenApiOperationTransformer((operation, _, _) =>
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = name,
                In = ParameterLocation.Header,
                Required = true,
                Description = description,
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            });
            return Task.CompletedTask;
        });

    public static RouteHandlerBuilder WithResponseHeader(
        this RouteHandlerBuilder endpoint, string statusCode, string name, string description) =>
        endpoint.AddOpenApiOperationTransformer((operation, _, _) =>
        {
            var response = (OpenApiResponse)operation.Responses![statusCode];
            response.Headers ??= new Dictionary<string, IOpenApiHeader>();
            response.Headers[name] = new OpenApiHeader
            {
                Description = description,
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            };
            return Task.CompletedTask;
        });

    public static RouteHandlerBuilder WithBadRequestProblemVariants(
        this RouteHandlerBuilder endpoint, string description) =>
        endpoint.AddOpenApiOperationTransformer(async (operation, context, cancellationToken) =>
        {
            var response = (OpenApiResponse)operation.Responses!["400"];
            var problem = await context.GetOrCreateSchemaAsync(typeof(ProblemDetails), cancellationToken: cancellationToken);
            var mediaType = response.Content!["application/problem+json"];

            response.Description = description;
            mediaType.Schema = new OpenApiSchema { AnyOf = [mediaType.Schema!, problem] };
        });
}
