using EpsilonWebApp.Application;
using EpsilonWebApp.Application.Customers;
using EpsilonWebApp.Application.Persistence;
using EpsilonWebApp.Infrastructure.Persistence;
using EpsilonWebApp.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EpsilonWebApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureDependencies(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection for SQL Server.");
            }

            options.UseSqlServer(connectionString);
        });

        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<ICustomerQueries, CustomerQueries>();
        services.AddSingleton<IGuidIdGenerator, SqlServerGuidIdGenerator>();
        return services;
    }
}
