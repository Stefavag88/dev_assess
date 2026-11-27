using EpsilonWebApp.Core.Result;

namespace EpsilonWebApp.Domain.Customers;

public sealed class Customer
{
    public Guid Id { get; private set; }
    public string? CompanyName { get; private set; }
    public string? ContactName { get; private set; }
    public string? Address { get; private set; }
    public string? City { get; private set; }
    public string? Region { get; private set; }
    public string? PostalCode { get; private set; }
    public string? Country { get; private set; }
    public string? Phone { get; private set; }

    private Customer() { } // EF Core

    private Customer(Guid id, CustomerDetails details)
    {
        Id = id;
        UpdateDetails(details);
    }

    public static Result<Customer> Create(Guid id, CustomerDetails details)
    {
        if (id == Guid.Empty)
        {
            return Result<Customer>.Failure(new AppError(
                "customer.validationFailed",
                ResultErrorCode.ValidationError,
                new Dictionary<string, string[]> { [nameof(Id)] = ["Customer ID must not be empty."] }));
        }

        return Result<Customer>.Success(new Customer(id, details));
    }

    public void UpdateDetails(CustomerDetails details)
    {
        CompanyName = NormalizeOptionalText(details.CompanyName);
        ContactName = NormalizeOptionalText(details.ContactName);
        Address = NormalizeOptionalText(details.Address);
        City = NormalizeOptionalText(details.City);
        Region = NormalizeOptionalText(details.Region);
        PostalCode = NormalizeOptionalText(details.PostalCode);
        Country = NormalizeOptionalText(details.Country);
        Phone = NormalizeOptionalText(details.Phone);
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
