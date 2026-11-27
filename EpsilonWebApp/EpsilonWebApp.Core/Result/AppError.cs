namespace EpsilonWebApp.Core.Result;

public sealed record AppError(
    string Code,
    ResultErrorCode StatusCode,
    IReadOnlyDictionary<string, string[]>? ValidationErrors = null,
    string? Message = null);
