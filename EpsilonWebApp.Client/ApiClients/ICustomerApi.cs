using EpsilonWebApp.Contracts.Customers;
using Refit;

namespace EpsilonWebApp.Client.ApiClients;

internal interface ICustomerApi
{
    [Get("/api/customers")]
    Task<ApiResponse<CustomerPageResponse>> ListCustomersAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    [Get("/api/customers/{id}")]
    Task<ApiResponse<CustomerResponse>> GetCustomerAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    [Post("/api/customers")]
    Task<ApiResponse<CustomerResponse>> CreateCustomerAsync(
        [Body] CustomerRequest request,
        CancellationToken cancellationToken = default);

    [Put("/api/customers/{id}")]
    Task<IApiResponse> UpdateCustomerAsync(
        Guid id,
        [Body] CustomerRequest request,
        CancellationToken cancellationToken = default);

    [Delete("/api/customers/{id}")]
    Task<IApiResponse> DeleteCustomerAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
