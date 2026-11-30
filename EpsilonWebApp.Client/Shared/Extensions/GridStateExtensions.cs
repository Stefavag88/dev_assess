using System.Text.Json;
using EpsilonWebApp.Contracts.Common;
using MudBlazor;
using SortDirection = EpsilonWebApp.Contracts.Common.SortDirection;

namespace EpsilonWebApp.Client.Shared.Extensions;

internal static class GridStateExtensions
{
    public static PagedRequest ToPagedRequest<T>(this GridState<T> state)
    {
        var sorts = state.SortDefinitions
            .Select(sort => new SortOption(
                JsonNamingPolicy.CamelCase.ConvertName(sort.SortBy),
                sort.Descending ? SortDirection.Desc : SortDirection.Asc))
            .ToArray();
        return new PagedRequest(state.Page + 1, state.PageSize, sorts);
    }
}
