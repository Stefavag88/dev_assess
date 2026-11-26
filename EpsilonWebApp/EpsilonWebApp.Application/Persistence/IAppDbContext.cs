using EpsilonWebApp.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.Application.Persistence;

public interface IAppDbContext
{
    DbSet<Customer> Customers { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
