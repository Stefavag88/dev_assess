using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EpsilonWebApp.Infrastructure.Persistence.Constraints;

internal sealed class SqlServerUniqueConstraintViolationMatcher : IUniqueConstraintViolationMatcher
{
    public string ProviderName => "Microsoft.EntityFrameworkCore.SqlServer";

    public bool Matches(Exception exception, IIndex index) =>
        exception is SqlException { Number: 2601 } sqlException
        && index.GetDatabaseName() is { } databaseName
        && sqlException.Message.Contains($"'{databaseName}'", StringComparison.Ordinal);
}
