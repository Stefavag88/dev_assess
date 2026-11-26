using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Customers.DeleteCustomer;

namespace EpsilonWebApp.UnitTests.Customers;

public sealed class DeleteCustomerHandlerTests
{
    [Fact]
    public async Task Deleting_a_missing_customer_returns_not_found()
    {
        await using var db = CustomerTestDbContext.Create();
        var handler = new DeleteCustomerHandler(db);

        var result = await handler.HandleAsync(Guid.NewGuid(), TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(CustomerErrors.NotFound, result.Error);
    }
}
