using EpsilonWebApp.Application;
using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Infrastructure.Persistence;
using EpsilonWebApp.Infrastructure.Persistence.Constraints;
using EpsilonWebApp.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EpsilonWebApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureDependencies(
        this IServiceCollection services,
        IConfiguration configuration,
        bool seedDemoCustomers)
    {
        services.AddSingleton<IGuidIdGenerator, SqlServerGuidIdGenerator>();
        services.AddSingleton<IInterceptor, UniqueConstraintViolationInterceptor>();
        services.AddSingleton<IUniqueConstraintViolationMatcher, SqlServerUniqueConstraintViolationMatcher>();

        services.AddDbContext<AppDbContext>((provider, options) =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection for SQL Server.");
            }

            options
                .UseSqlServer(connectionString)
                .AddInterceptors(provider.GetServices<IInterceptor>());

            if (seedDemoCustomers)
            {
                var idGenerator = provider.GetRequiredService<IGuidIdGenerator>();
                options
                    .UseSeeding((context, _) => DemoCustomerSeeder.Seed(context, idGenerator))
                    .UseAsyncSeeding((context, _, cancellationToken) =>
                        DemoCustomerSeeder.SeedAsync(context, idGenerator, cancellationToken));
            }
        });

        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());

        //Customers
        services.AddScoped<ICustomerQueries, CustomerQueries>();

        return services;
    }
}
