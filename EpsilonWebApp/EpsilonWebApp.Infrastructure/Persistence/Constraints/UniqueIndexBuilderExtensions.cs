using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EpsilonWebApp.Infrastructure.Persistence.Constraints;

internal static class UniqueIndexBuilderExtensions
{
    internal const string ConflictIdAnnotation = "EpsilonWebApp:ConflictId";

    public static IndexBuilder HasConflictId(this IndexBuilder index, string conflictId) =>
        index.HasAnnotation(ConflictIdAnnotation, conflictId);
}
