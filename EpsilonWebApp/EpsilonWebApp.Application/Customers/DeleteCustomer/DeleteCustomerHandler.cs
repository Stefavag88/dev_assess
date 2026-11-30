using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Core.Customers;
using EpsilonWebApp.Core.Result;

namespace EpsilonWebApp.Application.Customers.DeleteCustomer;

public sealed class DeleteCustomerHandler(IAppDbContext db)
{
    public async Task<VoidResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FindAsync([id], cancellationToken);
        if (customer is null)
            return VoidResult.Failure(CustomerErrors.NotFound);

        db.Customers.Remove(customer);
        await db.SaveChangesAsync(cancellationToken);

        return VoidResult.Success();
    }
}
