using EpsilonWebApp.Domain.Customers;
using EpsilonWebApp.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EpsilonWebApp.IntegrationTests.Customers;

public sealed class CustomerConfigurationTests
{
    [Fact]
    public void Sql_server_model_indexes_the_customer_paging_order()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer()
            .Options;
        using var db = new AppDbContext(options);

        var customer = db.Model.FindEntityType(typeof(Customer))!;
        var companyName = customer.FindProperty(nameof(Customer.CompanyName))!;
        Assert.Equal("nvarchar(100)", companyName.GetColumnType());
        Assert.True(companyName.IsNullable);

        var index = Assert.Single(customer.GetIndexes(),
            index => index.GetDatabaseName() == "IX_Customers_CompanyName_Id");
        Assert.Collection(index.Properties,
            property => Assert.Equal(nameof(Customer.CompanyName), property.Name),
            property => Assert.Equal(nameof(Customer.Id), property.Name));
    }

    [Fact]
    public void Sql_server_migrations_match_the_model_and_create_the_paging_index()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer()
            .Options;
        using var db = new AppDbContext(options);

        Assert.False(db.Database.HasPendingModelChanges());

        var migrationSql = db.GetService<IMigrator>().GenerateScript();
        Assert.Contains("ALTER TABLE [Customers] ALTER COLUMN [CompanyName] nvarchar(100) NULL", migrationSql);
        Assert.Contains("CREATE INDEX [IX_Customers_CompanyName_Id] ON [Customers] ([CompanyName], [Id])", migrationSql);
    }
}
