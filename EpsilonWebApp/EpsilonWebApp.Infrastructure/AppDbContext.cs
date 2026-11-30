using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Domain.Customers;
using EpsilonWebApp.Infrastructure.Persistence.Configurations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.Infrastructure;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IAppDbContext
{
    public DbSet<Customer> Customers => Set<Customer>();

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch (DbUpdateException exception) when (IsCustomerDetailsConflict(exception))
        {
            throw new DuplicateCustomerException(exception);
        }
    }

    private bool IsCustomerDetailsConflict(DbUpdateException exception) =>
        exception.InnerException is SqlException sqlException
            ? sqlException.Number == 2601
                && sqlException.Message.Contains($"'{CustomerConfiguration.UniqueDetailsIndex}'", StringComparison.Ordinal)
            : Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite"
                && exception.InnerException?.Message.Contains(
                    "UNIQUE constraint failed: Customers.CompanyName, Customers.ContactName, Customers.Phone",
                    StringComparison.Ordinal) == true;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
