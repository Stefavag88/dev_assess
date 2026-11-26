using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.UnitTests.Customers;

internal sealed class CustomerTestDbContext(DbContextOptions<CustomerTestDbContext> options)
    : DbContext(options), IAppDbContext
{
    public DbSet<Customer> Customers => Set<Customer>();

    public static CustomerTestDbContext Create() =>
        new(new DbContextOptionsBuilder<CustomerTestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
}
