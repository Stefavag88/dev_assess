using Microsoft.EntityFrameworkCore.Metadata;

namespace EpsilonWebApp.Infrastructure.Persistence.Constraints;

public interface IUniqueConstraintViolationMatcher
{
    string ProviderName { get; }
    bool Matches(Exception exception, IIndex index);
}
