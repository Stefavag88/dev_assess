namespace EpsilonWebApp.Client.ApiClients;

internal sealed record CustomerResponse(
    Guid Id, string? CompanyName, string? ContactName, string? Address, string? City,
    string? Region, string? PostalCode, string? Country, string? Phone);

internal sealed record CustomerWriteRequest(
    string? CompanyName, string? ContactName, string? Address, string? City,
    string? Region, string? PostalCode, string? Country, string? Phone);

internal sealed record CustomerPageResponse(
    IReadOnlyList<CustomerResponse> Items, int PageNumber, int PageSize, int TotalCount, int TotalPages);
