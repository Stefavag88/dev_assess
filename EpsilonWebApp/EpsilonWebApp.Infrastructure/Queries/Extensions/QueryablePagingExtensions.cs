using EpsilonWebApp.Contracts.Common;
using EpsilonWebApp.Core.Common;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace EpsilonWebApp.Infrastructure.Queries.Extensions;

public static class QueryablePagingExtensions
{
    public static async Task<PagedResult<TDto>> ToPagedResultAsync<TEntity, TDto>(
        this IOrderedQueryable<TEntity> query,
        PagedRequest request,
        Expression<Func<TEntity, TDto>> selector,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(request.PageNumber, PagedRequest.DefaultPageNumber);
        var pageSize = request.PageSize < 1
            ? PagedRequest.DefaultPageSize
            : Math.Min(request.PageSize, PagedRequest.MaxPageSize);

        var totalCount = await query.CountAsync(cancellationToken);
        var offset = (long)(pageNumber - 1) * pageSize;

        IReadOnlyList<TDto> items = offset >= totalCount
            ? []
            : await query.Skip((int)offset).Take(pageSize).Select(selector).ToListAsync(cancellationToken);

        return new PagedResult<TDto>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}
