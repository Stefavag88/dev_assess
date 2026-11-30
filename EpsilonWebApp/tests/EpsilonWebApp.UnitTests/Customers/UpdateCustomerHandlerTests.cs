using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Customers.UpdateCustomer;
using EpsilonWebApp.Core.Customers;

namespace EpsilonWebApp.UnitTests.Customers;

public sealed class UpdateCustomerHandlerTests
{
    [Fact]
    public async Task Updating_a_missing_customer_returns_not_found()
    {
        await using var db = CustomerTestDbContext.Create();
        var handler = new UpdateCustomerHandler(db);
        var request = new CustomerWriteRequest("Acme", null, null, null, null, null, null, null);

        var result = await handler.HandleAsync(Guid.NewGuid(), Guid.NewGuid(), request, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(CustomerErrors.NotFound, result.Error);
    }
}
