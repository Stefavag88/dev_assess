using EpsilonWebApp.Core.Customers;
using EpsilonWebApp.Core.Result;

namespace EpsilonWebApp.Domain.Customers;

public sealed class Customer
{
    public Guid Id { get; private set; }
    public string CompanyName { get; private set; } = null!;
    public string ContactName { get; private set; } = null!;
    public string? Address { get; private set; }
    public string? City { get; private set; }
    public string? Region { get; private set; }
    public string? PostalCode { get; private set; }
    public string? Country { get; private set; }
    public string Phone { get; private set; } = null!;

    private Customer() { } // EF Core

    private Customer(Guid id) => Id = id;

    public static Result<Customer> Create(Guid id, CustomerDetails details)
    {
        if (id == Guid.Empty)
        {
            return Result<Customer>.Failure(new AppError(
                "customer.validationFailed",
                ResultErrorCode.ValidationError,
                new Dictionary<string, string[]> { [nameof(Id)] = ["Customer ID must not be empty."] }));
        }

        var customer = new Customer(id);
        var result = customer.UpdateDetails(details);
        return result.IsSuccess ? Result<Customer>.Success(customer) : Result<Customer>.Failure(result.Error!);
    }

    public VoidResult UpdateDetails(CustomerDetails details)
    {
        var errors = new Dictionary<string, string[]>();

        ValidateRequiredText(details.CompanyName, nameof(CompanyName), "Company name", CustomerFieldLimits.CompanyName, errors);
        ValidateRequiredText(details.ContactName, nameof(ContactName), "Contact name", CustomerFieldLimits.ContactName, errors);
        ValidateRequiredText(details.Phone, nameof(Phone), "Phone", CustomerFieldLimits.Phone, errors);

        if (errors.Count > 0)
            return VoidResult.Failure(new AppError("customer.validationFailed", ResultErrorCode.ValidationError, errors));

        CompanyName = details.CompanyName!.Trim();
        ContactName = details.ContactName!.Trim();
        Address = NormalizeOptionalText(details.Address);
        City = NormalizeOptionalText(details.City);
        Region = NormalizeOptionalText(details.Region);
        PostalCode = NormalizeOptionalText(details.PostalCode);
        Country = NormalizeOptionalText(details.Country);
        Phone = details.Phone!.Trim();
        return VoidResult.Success();
    }

    private static void ValidateRequiredText(
        string? value, string field, string label, int maxLength, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
            errors[field] = [$"{label} is required."];
        else if (value.Length > maxLength)
            errors[field] = [$"{label} must be at most {maxLength} characters."];
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
