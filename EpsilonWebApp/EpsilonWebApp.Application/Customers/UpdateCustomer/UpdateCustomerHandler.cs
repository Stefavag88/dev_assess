using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Core.Result;

namespace EpsilonWebApp.Application.Customers.UpdateCustomer;

public sealed class UpdateCustomerHandler(IAppDbContext db)
{
    public async Task<VoidResult> HandleAsync(Guid id, CustomerWriteRequest request, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FindAsync([id], cancellationToken);
        if (customer is null)
            return VoidResult.Failure(CustomerErrors.NotFound);

        customer.UpdateDetails(request.ToDetails());
        await db.SaveChangesAsync(cancellationToken);

        return VoidResult.Success();
    }
}
