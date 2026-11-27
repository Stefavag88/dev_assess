using EpsilonWebApp.Core.Result;

namespace EpsilonWebApp.Application.Customers;

public static class CustomerErrors
{
    public static AppError NotFound { get; } =
        new("customer.notFound", ResultErrorCode.NotFound, Message: "Customer not found.");
}
