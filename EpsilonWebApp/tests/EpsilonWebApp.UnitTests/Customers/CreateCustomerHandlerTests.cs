using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Customers.CreateCustomer;

namespace EpsilonWebApp.UnitTests.Customers;

public sealed class CreateCustomerHandlerTests
{
    [Fact]
    public async Task Creates_a_customer_with_a_server_generated_id()
    {
        await using var db = CustomerTestDbContext.Create();
        var handler = new CreateCustomerHandler(db);
        var request = new CustomerWriteRequest("Acme", null, null, null, null, null, null, "210 000 0000");
        var cancellationToken = TestContext.Current.CancellationToken;

        var result = await handler.HandleAsync(request, cancellationToken);

        Assert.True(result.IsSuccess);
        var created = Assert.IsType<CustomerDto>(result.Value);
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal(request.CompanyName, created.CompanyName);
        Assert.Equal(request.Phone, created.Phone);
    }
}
