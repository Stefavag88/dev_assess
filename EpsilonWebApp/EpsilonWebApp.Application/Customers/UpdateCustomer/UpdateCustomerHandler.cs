using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Core.Result;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.Application.Customers.UpdateCustomer;

public sealed class UpdateCustomerHandler(IAppDbContext db)
{
    public async Task<VoidResult> HandleAsync(Guid id, CustomerWriteRequest request, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FindAsync([id], cancellationToken);
        if (customer is null)
            return VoidResult.Failure(CustomerErrors.NotFound);

        request.ApplyTo(customer);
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
