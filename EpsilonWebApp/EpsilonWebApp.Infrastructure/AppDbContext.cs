using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IAppDbContext
{
    public DbSet<Customer> Customers => Set<Customer>();
}
