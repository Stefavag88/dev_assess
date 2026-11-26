using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Core.Result;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.Application.Customers.DeleteCustomer;

public sealed class DeleteCustomerHandler(IAppDbContext db)
{
    public async Task<VoidResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FindAsync([id], cancellationToken);
        if (customer is null)
            return VoidResult.Failure(CustomerErrors.NotFound);

        db.Customers.Remove(customer);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return VoidResult.Failure(CustomerErrors.NotFound);
        }

        return VoidResult.Success();
    }
}
