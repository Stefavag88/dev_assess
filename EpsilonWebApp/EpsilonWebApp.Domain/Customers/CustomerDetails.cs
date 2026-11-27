namespace EpsilonWebApp.Domain.Customers;

public sealed record CustomerDetails(
    string? CompanyName = null,
    string? ContactName = null,
    string? Address = null,
    string? City = null,
    string? Region = null,
    string? PostalCode = null,
    string? Country = null,
    string? Phone = null);
