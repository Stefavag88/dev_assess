using EpsilonWebApp.Domain.Customers;

namespace EpsilonWebApp.Application.Customers;

public sealed record CustomerWriteRequest(
    string? CompanyName,
    string? ContactName,
    string? Address,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country,
    string? Phone)
{
    internal void ApplyTo(Customer customer)
    {
        customer.CompanyName = CompanyName;
        customer.ContactName = ContactName;
        customer.Address = Address;
        customer.City = City;
        customer.Region = Region;
        customer.PostalCode = PostalCode;
        customer.Country = Country;
        customer.Phone = Phone;
    }
}
