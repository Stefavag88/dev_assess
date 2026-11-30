namespace EpsilonWebApp.Contracts.Common;

public sealed record PagedRequest(
    int PageNumber = PagedRequest.DefaultPageNumber,
    int PageSize = PagedRequest.DefaultPageSize,
    IReadOnlyList<SortOption>? Sorts = null)
{
    public const int DefaultPageNumber = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
