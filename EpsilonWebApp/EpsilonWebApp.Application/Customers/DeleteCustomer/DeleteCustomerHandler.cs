using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Core.Customers;
using EpsilonWebApp.Core.Result;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.Application.Customers.DeleteCustomer;

public sealed class DeleteCustomerHandler(IAppDbContext db)
{
    public async Task<VoidResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var deletedCount = await db.Customers
            .Where(customer => customer.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        return deletedCount == 0
            ? VoidResult.Failure(CustomerErrors.NotFound)
            : VoidResult.Success();
    }
}
