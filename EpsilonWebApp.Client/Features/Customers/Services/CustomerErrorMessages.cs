using System.Globalization;
using System.Net;
using System.Resources;
using System.Text.Json;
using EpsilonWebApp.Core.Customers;
using Refit;

namespace EpsilonWebApp.Client.Features.Customers.Services;

internal static class CustomerErrorMessages
{
    private static readonly ResourceManager Resources = new(typeof(CustomerErrorMessages));

    public static string CompanyNameValidation => FormatLimit(nameof(CompanyNameValidation), CustomerFieldLimits.CompanyName);
    public static string ContactNameValidation => FormatLimit(nameof(ContactNameValidation), CustomerFieldLimits.ContactName);
    public static string PhoneValidation => FormatLimit(nameof(PhoneValidation), CustomerFieldLimits.Phone);

    public static string Describe(IApiResponse response, string fallbackResourceName) => response.StatusCode switch
    {
        HttpStatusCode.Unauthorized => Get("SignInRequired"),
        HttpStatusCode.Forbidden => Get("AccessDenied"),
        _ => DescribeProblem((response.Error as ApiException)?.Content) ?? Get(fallbackResourceName)
    };

    private static string? DescribeProblem(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return null;

        try
        {
            using var document = JsonDocument.Parse(content);
            var problem = document.RootElement;
            if (problem.ValueKind != JsonValueKind.Object)
                return null;

            var code = problem.TryGetProperty("code", out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;

            return code switch
            {
                CustomerErrors.NotFoundCode or CustomerErrors.DuplicateDetailsCode or CustomerErrors.InvalidSortCode
                    or CustomerErrors.StaleRevisionCode => Get(code),
                CustomerErrors.ValidationFailedCode => DescribeValidation(problem) ?? Get(CustomerErrors.ValidationFailedCode),
                _ => DescribeValidation(problem)
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? DescribeValidation(JsonElement problem)
    {
        if (!problem.TryGetProperty("errors", out var errors) || errors.ValueKind != JsonValueKind.Object)
            return null;

        var messages = errors.EnumerateObject().Select(error => error.Name.ToLowerInvariant() switch
        {
            "companyname" => CompanyNameValidation,
            "contactname" => ContactNameValidation,
            "phone" => PhoneValidation,
            "id" => Get("InvalidCustomerId"),
            _ => Get(CustomerErrors.ValidationFailedCode)
        });
        return string.Join(" ", messages.DefaultIfEmpty(Get(CustomerErrors.ValidationFailedCode)).Distinct());
    }

    private static string FormatLimit(string key, int limit) =>
        string.Format(CultureInfo.CurrentUICulture, Get(key), limit);

    private static string Get(string key) => Resources.GetString(key) ?? Resources.GetString("OperationFailed")!;
}
