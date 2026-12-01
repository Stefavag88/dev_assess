using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Core.Customers;
using EpsilonWebApp.Core.Result;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.Application.Customers.UpdateCustomer;

public sealed class UpdateCustomerHandler(IAppDbContext db)
{
    public async Task<VoidResult> HandleAsync(
        Guid id, Guid? expectedRevision, CustomerWriteRequest request, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FindAsync([id], cancellationToken);
        if (customer is null)
            return VoidResult.Failure(CustomerErrors.NotFound);

        if (customer.Revision != expectedRevision)
            return VoidResult.Failure(CustomerErrors.StaleRevision);

        var updated = customer.UpdateDetails(request.ToDetails());
        if (!updated.IsSuccess)
            return updated;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return VoidResult.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return VoidResult.Failure(CustomerErrors.StaleRevision);
        }
        catch (UniqueConstraintViolationException exception) when (exception.ConstraintId == CustomerConstraints.Details)
        {
            return VoidResult.Failure(CustomerErrors.DuplicateDetails);
        }
    }
}
