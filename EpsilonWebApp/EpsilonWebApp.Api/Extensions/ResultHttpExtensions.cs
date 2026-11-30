using EpsilonWebApp.Core.Result;

namespace EpsilonWebApp.Api.Extensions;

public static class ResultHttpExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value!) : result.Error!.ToProblem();

    public static IResult ToHttpResult(this VoidResult result, Func<IResult> onSuccess) =>
        result.IsSuccess ? onSuccess() : result.Error!.ToProblem();

    public static IResult ToProblem(this AppError error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };

        return error.StatusCode switch
        {
            ResultErrorCode.ValidationError when error.ValidationErrors is { Count: > 0 } errors =>
                Results.ValidationProblem(new Dictionary<string, string[]>(errors),
                    title: error.Message, extensions: extensions),
            ResultErrorCode.ValidationError =>
                Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: error.Message, extensions: extensions),
            ResultErrorCode.NotFound =>
                Results.Problem(statusCode: StatusCodes.Status404NotFound, title: error.Message, extensions: extensions),
            ResultErrorCode.Conflict =>
                Results.Problem(statusCode: StatusCodes.Status409Conflict, title: error.Message, extensions: extensions),
            ResultErrorCode.PreconditionFailed =>
                Results.Problem(statusCode: StatusCodes.Status412PreconditionFailed, title: error.Message, extensions: extensions),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }
}
