namespace EpsilonWebApp.Contracts.Customers;

public sealed record CustomerPageResponse(
    IReadOnlyList<CustomerResponse> Items,
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages);
