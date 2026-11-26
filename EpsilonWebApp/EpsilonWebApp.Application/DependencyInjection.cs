using EpsilonWebApp.Application.Customers.CreateCustomer;
using Microsoft.Extensions.DependencyInjection;

namespace EpsilonWebApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationDependencies(this IServiceCollection services)
    {
        services.AddScoped<CreateCustomerHandler>();
        return services;
    }
}
