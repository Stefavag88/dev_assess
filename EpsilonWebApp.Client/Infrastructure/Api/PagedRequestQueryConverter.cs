using EpsilonWebApp.Contracts.Common;
using Refit;

namespace EpsilonWebApp.Client.Infrastructure.Api;

internal sealed class PagedRequestQueryConverter : IQueryConverter<PagedRequest>
{
    public void Flatten(
        PagedRequest request, string keyPrefix, ref GeneratedQueryStringBuilder builder, RefitSettings settings)
    {
        builder.AddFormatted($"{keyPrefix}pageNumber", request.PageNumber, null, false);
        builder.AddFormatted($"{keyPrefix}pageSize", request.PageSize, null, false);

        foreach (var sort in request.Sorts ?? [])
        {
            builder.Add($"{keyPrefix}sort", $"{sort.Field}:{sort.Direction.ToString().ToLowerInvariant()}", false);
        }
    }
}
