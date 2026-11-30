using EpsilonWebApp.Infrastructure.Persistence.Constraints;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EpsilonWebApp.IntegrationTests.Infrastructure;

internal sealed class SqliteUniqueConstraintViolationMatcher : IUniqueConstraintViolationMatcher
{
    public string ProviderName => "Microsoft.EntityFrameworkCore.Sqlite";

    public bool Matches(Exception exception, IIndex index)
    {
        if (exception is not SqliteException { SqliteExtendedErrorCode: 2067 } sqliteException
            || StoreObjectIdentifier.Create(index.DeclaringEntityType, StoreObjectType.Table) is not { } table)
            return false;

        var columns = index.Properties.Select(property => $"{table.Name}.{property.GetColumnName(table)}");
        var identifier = string.Join(", ", columns);
        return sqliteException.Message.EndsWith($"'UNIQUE constraint failed: {identifier}'.", StringComparison.Ordinal);
    }
}
