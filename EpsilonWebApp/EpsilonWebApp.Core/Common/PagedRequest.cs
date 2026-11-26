namespace EpsilonWebApp.Core.Common;

public sealed record PagedRequest(
    int PageNumber = PagedRequest.DefaultPageNumber,
    int PageSize = PagedRequest.DefaultPageSize)
{
    public const int DefaultPageNumber = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
