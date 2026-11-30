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
        Assert.False(companyName.IsNullable);

        var index = Assert.Single(customer.GetIndexes(),
            index => index.GetDatabaseName() == "IX_Customers_CompanyName_Id");
        Assert.Collection(index.Properties,
            property => Assert.Equal(nameof(Customer.CompanyName), property.Name),
            property => Assert.Equal(nameof(Customer.Id), property.Name));
    }

    [Fact]
    public void Sql_server_migrations_make_the_customer_details_required_and_unique()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer()
            .Options;
        using var db = new AppDbContext(options);

        Assert.False(db.Database.HasPendingModelChanges());

        var migrationSql = db.GetService<IMigrator>().GenerateScript();
        Assert.Contains("ALTER TABLE [Customers] ALTER COLUMN [CompanyName] nvarchar(100) NOT NULL", migrationSql);
        Assert.Contains("ALTER TABLE [Customers] ALTER COLUMN [ContactName] nvarchar(100) NOT NULL", migrationSql);
        Assert.Contains("ALTER TABLE [Customers] ALTER COLUMN [Phone] nvarchar(50) NOT NULL", migrationSql);
        Assert.Contains("CREATE INDEX [IX_Customers_CompanyName_Id] ON [Customers] ([CompanyName], [Id])", migrationSql);
        Assert.Contains("CREATE UNIQUE INDEX [UX_Customers_CompanyName_ContactName_Phone] ON [Customers] ([CompanyName], [ContactName], [Phone])", migrationSql);
    }

    [Fact]
    public void Sql_server_migration_backfills_customer_revisions_before_requiring_them()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer().Options;
        using var db = new AppDbContext(options);

        var revision = db.Model.FindEntityType(typeof(Customer))!.FindProperty(nameof(Customer.Revision))!;
        Assert.True(revision.IsConcurrencyToken);

        var migrationSql = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
        var add = migrationSql.IndexOf("ALTER TABLE [Customers] ADD [Revision] uniqueidentifier NULL", StringComparison.Ordinal);
        var backfill = migrationSql.IndexOf("UPDATE [Customers] SET [Revision] = NEWID()", StringComparison.Ordinal);
        var require = migrationSql.IndexOf("ALTER TABLE [Customers] ALTER COLUMN [Revision] uniqueidentifier NOT NULL", StringComparison.Ordinal);
        Assert.True(add >= 0 && add < backfill && backfill < require);
    }
}
