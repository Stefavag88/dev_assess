using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Contracts.Common;
using EpsilonWebApp.Core.Common;
using EpsilonWebApp.Core.Customers;
using EpsilonWebApp.Core.Result;
using EpsilonWebApp.Domain.Customers;
using EpsilonWebApp.Infrastructure.Queries.Extensions;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace EpsilonWebApp.Infrastructure.Queries;

public sealed class CustomerQueries(AppDbContext db) : ICustomerQueries
{
    private static readonly Dictionary<string, Expression<Func<Customer, string?>>> SortFields =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [nameof(Customer.CompanyName)] = customer => customer.CompanyName,
            [nameof(Customer.ContactName)] = customer => customer.ContactName,
            [nameof(Customer.Address)] = customer => customer.Address,
            [nameof(Customer.City)] = customer => customer.City,
            [nameof(Customer.Region)] = customer => customer.Region,
            [nameof(Customer.PostalCode)] = customer => customer.PostalCode,
            [nameof(Customer.Country)] = customer => customer.Country,
            [nameof(Customer.Phone)] = customer => customer.Phone
        };

    private static readonly Expression<Func<Customer, CustomerDto>> ToDto = customer => new CustomerDto(
        customer.Id,
        customer.CompanyName,
        customer.ContactName,
        customer.Address,
        customer.City,
        customer.Region,
        customer.PostalCode,
        customer.Country,
        customer.Phone,
        customer.Revision);

    public async Task<Result<PagedResult<CustomerDto>>> GetPageAsync(PagedRequest request, CancellationToken cancellationToken)
    {
        var query = db.Customers.AsNoTracking();

        if (!query.TryApplySorting(request.Sorts, SortFields, customer => customer.CompanyName, out var ordered))
            return Result<PagedResult<CustomerDto>>.Failure(CustomerErrors.InvalidSort);

        var page = await ordered
            .ThenBy(customer => customer.Id)
            .ToPagedResultAsync(request, ToDto, cancellationToken);

        return Result<PagedResult<CustomerDto>>.Success(page);
    }

    public Task<CustomerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Customers
            .AsNoTracking()
            .Where(customer => customer.Id == id)
            .Select(ToDto)
            .SingleOrDefaultAsync(cancellationToken);
}
