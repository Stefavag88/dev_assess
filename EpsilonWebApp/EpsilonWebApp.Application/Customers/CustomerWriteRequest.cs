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
    internal CustomerDetails ToDetails() =>
        new(CompanyName, ContactName, Address, City, Region, PostalCode, Country, Phone);
}
