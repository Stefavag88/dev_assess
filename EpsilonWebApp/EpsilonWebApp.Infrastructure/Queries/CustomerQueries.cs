using System.Linq.Expressions;
using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Core.Common;
using EpsilonWebApp.Domain.Customers;
using EpsilonWebApp.Infrastructure.Queries.Extensions;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.Infrastructure.Queries;

public sealed class CustomerQueries(AppDbContext db) : ICustomerQueries
{
    private static readonly Expression<Func<Customer, CustomerDto>> ToDto = customer => new CustomerDto(
        customer.Id,
        customer.CompanyName,
        customer.ContactName,
        customer.Address,
        customer.City,
        customer.Region,
        customer.PostalCode,
        customer.Country,
        customer.Phone);

    public Task<PagedResult<CustomerDto>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken) =>
        db.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.CompanyName)
            .ThenBy(customer => customer.Id)
            .ToPagedResultAsync(request, ToDto, cancellationToken);

    public Task<CustomerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Customers
            .AsNoTracking()
            .Where(customer => customer.Id == id)
            .Select(ToDto)
            .SingleOrDefaultAsync(cancellationToken);
}
