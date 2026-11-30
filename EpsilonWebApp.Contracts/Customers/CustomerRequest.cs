using System.ComponentModel.DataAnnotations;

namespace EpsilonWebApp.Contracts.Customers;

public sealed record CustomerRequest(
    [property: StringLength(100)] string? CompanyName,
    string? ContactName,
    string? Address,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country,
    string? Phone);
