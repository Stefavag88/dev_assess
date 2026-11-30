using EpsilonWebApp.Core.Result;

namespace EpsilonWebApp.Core.Customers;

public static class CustomerErrors
{
    public const string NotFoundCode = "customer.notFound";
    public const string DuplicateDetailsCode = "customer.duplicateDetails";
    public const string StaleRevisionCode = "customer.staleRevision";
    public const string InvalidSortCode = "customer.invalidSort";
    public const string ValidationFailedCode = "customer.validationFailed";

    public static AppError NotFound { get; } =
        new(NotFoundCode, ResultErrorCode.NotFound, Message: "Customer not found.");

    public static AppError DuplicateDetails { get; } =
        new(DuplicateDetailsCode, ResultErrorCode.Conflict,
            Message: "A customer with this company, contact, and phone already exists.");

    public static AppError StaleRevision { get; } =
        new(StaleRevisionCode, ResultErrorCode.PreconditionFailed,
            Message: "The customer changed after it was loaded.");

    public static AppError InvalidSort { get; } =
        new(InvalidSortCode, ResultErrorCode.ValidationError,
            new Dictionary<string, string[]> { ["sort"] = ["Specify a sortable customer column."] });

    public static AppError InvalidSortSyntax { get; } =
        new(InvalidSortCode, ResultErrorCode.ValidationError,
            new Dictionary<string, string[]> { ["sort"] = ["Specify a field followed by :asc or :desc for each sort option."] });

    public static AppError ValidationFailed(IReadOnlyDictionary<string, string[]> errors) =>
        new(ValidationFailedCode, ResultErrorCode.ValidationError, errors);
}
