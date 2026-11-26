namespace EpsilonWebApp.Core.Result;

public sealed class VoidResult
{
    public AppError? Error { get; }
    public bool IsSuccess => Error is null;

    private VoidResult(AppError? error)
    {
        Error = error;
    }

    public static VoidResult Success() => new(null);

    public static VoidResult Failure(AppError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(error);
    }
}
