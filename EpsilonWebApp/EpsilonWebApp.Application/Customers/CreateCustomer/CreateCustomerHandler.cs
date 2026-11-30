using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Core.Customers;
using EpsilonWebApp.Core.Result;
using EpsilonWebApp.Domain.Customers;

namespace EpsilonWebApp.Application.Customers.CreateCustomer;

public sealed class CreateCustomerHandler(IAppDbContext db, IGuidIdGenerator customerIdGenerator)
{
    public async Task<Result<CustomerDto>> HandleAsync(CustomerWriteRequest request, CancellationToken cancellationToken)
    {
        var result = Customer.Create(customerIdGenerator.Generate(), request.ToDetails());
        if (!result.IsSuccess)
            return Result<CustomerDto>.Failure(result.Error!);

        var customer = result.Value!;
        db.Customers.Add(customer);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException exception) when (exception.ConstraintId == CustomerConstraints.Details)
        {
            return Result<CustomerDto>.Failure(CustomerErrors.DuplicateDetails);
        }

        return Result<CustomerDto>.Success(new CustomerDto(
            customer.Id,
            customer.CompanyName,
            customer.ContactName,
            customer.Address,
            customer.City,
            customer.Region,
            customer.PostalCode,
            customer.Country,
            customer.Phone,
            customer.Revision));
    }
}
