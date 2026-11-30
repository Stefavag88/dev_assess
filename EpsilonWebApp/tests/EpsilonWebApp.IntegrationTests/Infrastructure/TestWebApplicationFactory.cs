using EpsilonWebApp.IntegrationTests.Authentication;
using EpsilonWebApp.Infrastructure;
using EpsilonWebApp.Infrastructure.Persistence.Constraints;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace EpsilonWebApp.IntegrationTests.Infrastructure;

public sealed class TestWebApplicationFactory(bool useStaticClerkConfiguration = true) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Clerk:Issuer"] = TestClerkJwt.Issuer,
                ["Clerk:Audience"] = TestClerkJwt.Audience,
                ["Clerk:AuthorizedParties:0"] = TestClerkJwt.AuthorizedParty,
                ["Cors:AllowedOrigins:0"] = TestClerkJwt.AuthorizedParty
            }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDataProtectionProvider>();
            services.AddSingleton<IDataProtectionProvider, EphemeralDataProtectionProvider>();

            if (useStaticClerkConfiguration)
            {
                services.PostConfigure<JwtBearerOptions>(TestClerkJwt.Scheme, options =>
                {
                    options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(
                        TestClerkJwt.CreateConfiguration());
                });
            }

            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

            services.AddSingleton<IUniqueConstraintViolationMatcher, SqliteUniqueConstraintViolationMatcher>();

            // The in-memory database lives as long as this factory's connection stays open.
            services.AddSingleton<SqliteConnection>(_ =>
            {
                var connection = new SqliteConnection("Data Source=:memory:");
                connection.Open();
                return connection;
            });

            services.AddDbContext<AppDbContext>((provider, options) =>
                options.UseSqlite(provider.GetRequiredService<SqliteConnection>())
                    .AddInterceptors(provider.GetServices<IInterceptor>()));
        });
    }

    public async Task InitializeDatabaseAsync(CancellationToken cancellationToken = default)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync(cancellationToken);
    }
}
