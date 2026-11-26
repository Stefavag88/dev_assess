using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Domain.Customers;

namespace EpsilonWebApp.Application.Customers.CreateCustomer;

public sealed class CreateCustomerHandler(IAppDbContext db)
{
    public async Task<CustomerDto> HandleAsync(CustomerWriteRequest request, CancellationToken cancellationToken)
    {
        var customer = new Customer { Id = Guid.NewGuid() };
        request.ApplyTo(customer);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);

        return new CustomerDto(
            customer.Id,
            customer.CompanyName,
            customer.ContactName,
            customer.Address,
            customer.City,
            customer.Region,
            customer.PostalCode,
            customer.Country,
            customer.Phone);
    }
}
