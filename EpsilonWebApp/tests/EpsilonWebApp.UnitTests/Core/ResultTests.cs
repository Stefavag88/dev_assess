using EpsilonWebApp.Core.Result;

namespace EpsilonWebApp.UnitTests.Core;

public sealed class ResultTests
{
    [Fact]
    public void Success_exposes_the_value()
    {
        var value = Guid.NewGuid();

        var result = Result<Guid>.Success(value);

        Assert.True(result.IsSuccess);
        Assert.Equal(value, result.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Failure_exposes_the_error()
    {
        var error = new AppError("customer.notFound", ResultErrorCode.NotFound);

        var result = Result<string>.Failure(error);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Same(error, result.Error);
    }

    [Fact]
    public void Void_result_represents_success_or_failure_without_a_value()
    {
        var error = new AppError("customer.notFound", ResultErrorCode.NotFound);

        Assert.True(VoidResult.Success().IsSuccess);

        var failure = VoidResult.Failure(error);
        Assert.False(failure.IsSuccess);
        Assert.Same(error, failure.Error);
    }
}
