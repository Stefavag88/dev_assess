namespace EpsilonWebApp.Contracts.Customers;

public sealed record CustomerResponse(
    Guid Id,
    string? CompanyName,
    string? ContactName,
    string? Address,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country,
    string? Phone);
