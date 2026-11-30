namespace EpsilonWebApp.Application.Persistence;

public sealed class UniqueConstraintViolationException(string constraintId, Exception innerException)
    : Exception($"The unique constraint '{constraintId}' was violated.", innerException)
{
    public string ConstraintId { get; } = constraintId;
}
