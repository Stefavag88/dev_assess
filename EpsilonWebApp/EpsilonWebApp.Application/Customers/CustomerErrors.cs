using EpsilonWebApp.Core.Result;

namespace EpsilonWebApp.Application.Customers;

public static class CustomerErrors
{
    public static AppError NotFound { get; } =
        new("customer.notFound", ResultErrorCode.NotFound, Message: "Customer not found.");

    public static AppError InvalidSort { get; } =
        new("customer.invalidSort", ResultErrorCode.ValidationError,
            new Dictionary<string, string[]> { ["sort"] = ["Specify a sortable customer column."] });
}
