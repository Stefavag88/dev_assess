using EpsilonWebApp.Application;
using EpsilonWebApp.Domain.Customers;
using Microsoft.EntityFrameworkCore;

namespace EpsilonWebApp.Infrastructure.Persistence;

internal static class DemoCustomerSeeder
{
    private static readonly (string Company, string Contact, string City, string Region, string Phone)[] DemoCustomers =
    [
        ("Alder Office Supply", "Jordan Lee", "Seattle", "WA", "+1 202-555-0101"),
        ("Aspen Commercial Print", "Morgan Park", "Denver", "CO", "+1 202-555-0102"),
        ("Bayside Catering", "Casey Brooks", "Boston", "MA", "+1 202-555-0103"),
        ("Birch Safety Equipment", "Riley Chen", "Portland", "OR", "+1 202-555-0104"),
        ("Blue Heron Packaging", "Taylor Reed", "Baltimore", "MD", "+1 202-555-0105"),
        ("Bridgeway Fixtures", "Avery Patel", "Philadelphia", "PA", "+1 202-555-0106"),
        ("Cedar Workshop", "Jamie Rivera", "Minneapolis", "MN", "+1 202-555-0107"),
        ("Clearwater Sign Supply", "Parker Evans", "Tampa", "FL", "+1 202-555-0108"),
        ("Clover Market Goods", "Rowan Mills", "Madison", "WI", "+1 202-555-0109"),
        ("Copperline Lighting", "Drew Bell", "Phoenix", "AZ", "+1 202-555-0110"),
        ("Driftwood Display", "Quinn Foster", "San Diego", "CA", "+1 202-555-0111"),
        ("Eastfield Paper", "Cameron Diaz", "Raleigh", "NC", "+1 202-555-0112"),
        ("Elm Street Furnishings", "Skyler Hall", "Columbus", "OH", "+1 202-555-0113"),
        ("Fieldstone Kitchen Supply", "Alex Shah", "Austin", "TX", "+1 202-555-0114"),
        ("Foxglove Garden Goods", "Devon Cole", "Richmond", "VA", "+1 202-555-0115"),
        ("Granite Tool Supply", "Reese Brown", "Concord", "NH", "+1 202-555-0116"),
        ("Harborline Audio", "Sam Novak", "Providence", "RI", "+1 202-555-0117"),
        ("Juniper Label Works", "Robin Singh", "Salt Lake City", "UT", "+1 202-555-0118"),
        ("Meadowbrook Coffee Supply", "Hayden Moore", "Nashville", "TN", "+1 202-555-0119"),
        ("Oakwell Storage", "Emery Scott", "Grand Rapids", "MI", "+1 202-555-0120"),
        ("Pinecrest Workwear", "Charlie Kim", "Boise", "ID", "+1 202-555-0121"),
        ("Stonebridge Textiles", "Kendall Ross", "Greenville", "SC", "+1 202-555-0122"),
        ("Willowbrook Paper Goods", "Micah Lane", "Kansas City", "MO", "+1 202-555-0123"),
    ];

    public static void Seed(DbContext db, IGuidIdGenerator idGenerator)
    {
        // EF also invokes seeding after a downgrade, when the current schema may be unavailable.
        if (db.Database.GetPendingMigrations().Any() || db.Set<Customer>().Any())
            return;

        db.Set<Customer>().AddRange(CreateCustomers(idGenerator));
        db.SaveChanges();
    }

    public static async Task SeedAsync(DbContext db, IGuidIdGenerator idGenerator, CancellationToken cancellationToken)
    {
        var pendingMigrations = await db.Database.GetPendingMigrationsAsync(cancellationToken);
        if (pendingMigrations.Any() || await db.Set<Customer>().AnyAsync(cancellationToken))
            return;

        db.Set<Customer>().AddRange(CreateCustomers(idGenerator));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static IEnumerable<Customer> CreateCustomers(IGuidIdGenerator idGenerator)
    {
        foreach (var demo in DemoCustomers)
        {
            var details = new CustomerDetails(demo.Company, demo.Contact,
                City: demo.City, Region: demo.Region, Country: "United States", Phone: demo.Phone);
            var result = Customer.Create(idGenerator.Generate(), details);
            yield return result.Value
                ?? throw new InvalidOperationException($"Invalid demo customer data for '{demo.Company}'.");
        }
    }
}
