using EpsilonWebApp.Core.Common;

namespace EpsilonWebApp.Application.Customers;

public interface ICustomerQueries
{
    Task<PagedResult<CustomerDto>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken);
    Task<CustomerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
