using EpsilonWebApp.Application.Customers.CreateCustomer;
using EpsilonWebApp.Application.Customers.DeleteCustomer;
using EpsilonWebApp.Application.Customers.UpdateCustomer;
using Microsoft.Extensions.DependencyInjection;

namespace EpsilonWebApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationDependencies(this IServiceCollection services)
    {
        services.AddScoped<CreateCustomerHandler>();
        services.AddScoped<UpdateCustomerHandler>();
        services.AddScoped<DeleteCustomerHandler>();
        return services;
    }
}
