using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Core.Customers;
using EpsilonWebApp.Domain.Customers;
using EpsilonWebApp.Infrastructure.Persistence.Constraints;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EpsilonWebApp.Infrastructure.Persistence.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(customer => customer.Id);
        builder.Property(customer => customer.Id).ValueGeneratedNever();
        builder.Property(customer => customer.Revision).IsConcurrencyToken();
        builder.Property(customer => customer.CompanyName).IsRequired().HasMaxLength(CustomerFieldLimits.CompanyName);
        builder.Property(customer => customer.ContactName).IsRequired().HasMaxLength(CustomerFieldLimits.ContactName);
        builder.Property(customer => customer.Phone).IsRequired().HasMaxLength(CustomerFieldLimits.Phone);

        builder.HasIndex(customer => new { customer.CompanyName, customer.Id });
        builder.HasIndex(customer => new { customer.CompanyName, customer.ContactName, customer.Phone })
            .HasDatabaseName("UX_Customers_CompanyName_ContactName_Phone")
            .IsUnique()
            .HasConflictId(CustomerConstraints.Details);
    }
}
