using EpsilonWebApp.Application.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EpsilonWebApp.Infrastructure.Persistence.Constraints;

internal sealed class UniqueConstraintViolationInterceptor(
    IEnumerable<IUniqueConstraintViolationMatcher> matchers) : SaveChangesInterceptor
{
    public override void SaveChangesFailed(DbContextErrorEventData eventData) => ThrowIfRegisteredViolation(eventData);

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        ThrowIfRegisteredViolation(eventData);
        return Task.CompletedTask;
    }

    private void ThrowIfRegisteredViolation(DbContextErrorEventData eventData)
    {
        if (eventData.Exception is not DbUpdateException { InnerException: { } providerException } updateException
            || eventData.Context is not { } context)
            return;

        var matcher = matchers.FirstOrDefault(candidate => candidate.ProviderName == context.Database.ProviderName);
        if (matcher is null)
            return;

        foreach (var index in context.Model.GetEntityTypes().SelectMany(entity => entity.GetDeclaredIndexes()))
        {
            if (index.IsUnique
                && index.FindAnnotation(UniqueIndexBuilderExtensions.ConflictIdAnnotation)?.Value is string conflictId
                && matcher.Matches(providerException, index))
            {
                throw new UniqueConstraintViolationException(conflictId, updateException);
            }
        }
    }
}
