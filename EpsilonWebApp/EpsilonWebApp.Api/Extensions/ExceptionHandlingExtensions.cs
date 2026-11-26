using System.Diagnostics;
using EpsilonWebApp.Api.Errors;

namespace EpsilonWebApp.Api.Extensions;

internal static class ExceptionHandlingExtensions
{
    public static IServiceCollection AddApiProblemDetails(this IServiceCollection services)
    {
        services.AddExceptionHandler<ApiExceptionHandler>();
        return services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
                if (Activity.Current is { IdFormat: ActivityIdFormat.W3C } activity)
                {
                    context.ProblemDetails.Extensions["otelTraceId"] = activity.TraceId.ToString();
                    context.ProblemDetails.Extensions["otelSpanId"] = activity.SpanId.ToString();
                }
            };
        });
    }
}
