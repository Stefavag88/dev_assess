using EpsilonWebApp.Api.Extensions;
using EpsilonWebApp.Core.Result;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EpsilonWebApp.IntegrationTests.Infrastructure;

public sealed class ResultHttpExtensionsTests
{
    [Fact]
    public void Validation_failure_preserves_field_errors_and_application_code()
    {
        var error = new AppError("customer.validationFailed", ResultErrorCode.ValidationError,
            new Dictionary<string, string[]> { ["Id"] = ["A customer ID is required."] });

        var response = Result<string>.Failure(error).ToHttpResult(value => Results.Ok(value));

        var result = Assert.IsType<ProblemHttpResult>(response);
        var problem = Assert.IsType<HttpValidationProblemDetails>(result.ProblemDetails);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
        Assert.Equal(error.Code, problem.Extensions["code"]);
        Assert.Equal("A customer ID is required.", Assert.Single(problem.Errors["Id"]));
    }
}
