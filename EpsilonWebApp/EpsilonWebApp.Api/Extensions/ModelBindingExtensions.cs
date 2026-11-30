using EpsilonWebApp.Contracts.Common;

namespace EpsilonWebApp.Api.Extensions;

internal static class ModelBindingExtensions
{
    public static bool TryBindPagedRequest(
        int pageNumber, int pageSize, string[]? sortValues, out PagedRequest request)
    {
        List<SortOption>? sorts = null;
        foreach (var value in sortValues ?? [])
        {
            var parts = value.Split(':', 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || parts[0].Length == 0
                || !Enum.TryParse<SortDirection>(parts[1], ignoreCase: true, out var direction)
                || !string.Equals(direction.ToString(), parts[1], StringComparison.OrdinalIgnoreCase))
            {
                request = new PagedRequest(pageNumber, pageSize);
                return false;
            }

            (sorts ??= []).Add(new SortOption(parts[0], direction));
        }

        request = new PagedRequest(pageNumber, pageSize, sorts);
        return true;
    }
}
