using EpsilonWebApp.Core.Result;
using EpsilonWebApp.Domain.Customers;

namespace EpsilonWebApp.UnitTests.Customers;

public sealed class CustomerTests
{
    [Fact]
    public void Create_rejects_an_empty_id()
    {
        var result = Customer.Create(Guid.Empty, new CustomerDetails());

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        var error = Assert.IsType<AppError>(result.Error);
        Assert.Equal(ResultErrorCode.ValidationError, error.StatusCode);
        Assert.Equal("Customer ID must not be empty.", Assert.Single(error.ValidationErrors![nameof(Customer.Id)]));
    }

    [Fact]
    public void Create_accepts_a_customer_without_details()
    {
        var id = Guid.NewGuid();

        var result = Customer.Create(id, new CustomerDetails());

        Assert.True(result.IsSuccess);
        var customer = Assert.IsType<Customer>(result.Value);
        Assert.Equal(id, customer.Id);
        Assert.Null(customer.CompanyName);
        Assert.Null(customer.ContactName);
    }

    [Fact]
    public void Update_normalizes_details_and_preserves_identity()
    {
        var id = Guid.NewGuid();
        var customer = Customer.Create(id, new CustomerDetails(CompanyName: "Acme")).Value!;

        customer.UpdateDetails(new CustomerDetails(CompanyName: "  ", PostalCode: "  105 57  ", Phone: " +30 210 000 0000 "));

        Assert.Equal(id, customer.Id);
        Assert.Null(customer.CompanyName);
        Assert.Equal("105 57", customer.PostalCode);
        Assert.Equal("+30 210 000 0000", customer.Phone);
    }
}
