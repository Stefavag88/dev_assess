namespace EpsilonWebApp.Application.Customers;

public sealed record CustomerDto(
    Guid Id,
    string CompanyName,
    string ContactName,
    string? Address,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country,
    string Phone,
    Guid Revision);
