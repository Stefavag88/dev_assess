using EpsilonWebApp.Contracts.Common;
using EpsilonWebApp.Core.Common;
using EpsilonWebApp.Core.Result;

namespace EpsilonWebApp.Application.Customers;

public interface ICustomerQueries
{
    Task<Result<PagedResult<CustomerDto>>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);
    Task<CustomerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
