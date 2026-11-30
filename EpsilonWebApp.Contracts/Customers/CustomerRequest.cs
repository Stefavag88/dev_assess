using System.ComponentModel.DataAnnotations;
using EpsilonWebApp.Core.Customers;

namespace EpsilonWebApp.Contracts.Customers;

public sealed record CustomerRequest(
    [property: Required, StringLength(CustomerFieldLimits.CompanyName)] string? CompanyName,
    [property: Required, StringLength(CustomerFieldLimits.ContactName)] string? ContactName,
    string? Address,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country,
    [property: Required, StringLength(CustomerFieldLimits.Phone)] string? Phone);
