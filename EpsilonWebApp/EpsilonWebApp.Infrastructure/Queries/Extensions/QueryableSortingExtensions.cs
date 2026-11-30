using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using EpsilonWebApp.Contracts.Common;

namespace EpsilonWebApp.Infrastructure.Queries.Extensions;

internal static class QueryableSortingExtensions
{
    public static bool TryApplySorting<TEntity, TKey>(
        this IQueryable<TEntity> query,
        IReadOnlyList<SortOption>? sorts,
        IReadOnlyDictionary<string, Expression<Func<TEntity, TKey>>> sortFields,
        Expression<Func<TEntity, TKey>> defaultKey,
        [NotNullWhen(true)] out IOrderedQueryable<TEntity>? ordered)
    {
        ordered = null;
        foreach (var sort in sorts ?? [])
        {
            if (!sortFields.TryGetValue(sort.Field, out var key))
                return false;

            ordered = sort.Direction switch
            {
                SortDirection.Asc => ordered is null ? query.OrderBy(key) : ordered.ThenBy(key),
                SortDirection.Desc => ordered is null ? query.OrderByDescending(key) : ordered.ThenByDescending(key),
                _ => null
            };
            if (ordered is null)
                return false;
        }

        ordered ??= query.OrderBy(defaultKey);
        return true;
    }
}
