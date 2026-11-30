using EpsilonWebApp.Application;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace EpsilonWebApp.Infrastructure.Persistence;

internal sealed class SqlServerGuidIdGenerator : IGuidIdGenerator
{
    private readonly SequentialGuidValueGenerator _generator = new();

    public Guid Generate()
    {
        // The sequential generator does not use the entity entry.
        return _generator.Next(null!);
    }
}
