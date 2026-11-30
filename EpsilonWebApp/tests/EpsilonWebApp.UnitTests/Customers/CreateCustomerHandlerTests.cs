using EpsilonWebApp.Application;
using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Customers.CreateCustomer;

namespace EpsilonWebApp.UnitTests.Customers;

public sealed class CreateCustomerHandlerTests
{
    [Fact]
    public async Task Creates_a_customer_with_a_server_generated_id()
    {
        await using var db = CustomerTestDbContext.Create();
        var customerId = Guid.Parse("a843426e-6b93-4852-bcac-84b5798f80c4");
        var handler = new CreateCustomerHandler(db, new FixedCustomerIdGenerator(customerId));
        var request = new CustomerWriteRequest("Acme", "Alex", null, null, null, null, null, "210 000 0000");
        var cancellationToken = TestContext.Current.CancellationToken;

        var result = await handler.HandleAsync(request, cancellationToken);

        Assert.True(result.IsSuccess);
        var created = Assert.IsType<CustomerDto>(result.Value);
        Assert.Equal(customerId, created.Id);
        Assert.Equal(request.CompanyName, created.CompanyName);
        Assert.Equal(request.Phone, created.Phone);
    }

    private sealed class FixedCustomerIdGenerator(Guid customerId) : IGuidIdGenerator
    {
        public Guid Generate() => customerId;
    }
}
