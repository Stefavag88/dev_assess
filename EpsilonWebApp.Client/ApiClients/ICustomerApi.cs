using EpsilonWebApp.Client.Authentication;
using EpsilonWebApp.Contracts.Common;
using EpsilonWebApp.Contracts.Customers;
using Refit;

namespace EpsilonWebApp.Client.ApiClients;

internal interface ICustomerApi
{
    [Get("/api/customers")]
    Task<ApiResponse<CustomerPageResponse>> ListCustomersAsync(
        [Query, QueryConverter(typeof(PagedRequestQueryConverter))] PagedRequest request,
        [Property(ClerkBearerTokenHandler.CustomerSessionOptionName)] CustomerSession session,
        CancellationToken cancellationToken = default);

    [Get("/api/customers/{id}")]
    Task<ApiResponse<CustomerResponse>> GetCustomerAsync(
        Guid id,
        [Property(ClerkBearerTokenHandler.CustomerSessionOptionName)] CustomerSession session,
        CancellationToken cancellationToken = default);

    [Post("/api/customers")]
    Task<ApiResponse<CustomerResponse>> CreateCustomerAsync(
        [Body] CustomerRequest request,
        [Property(ClerkBearerTokenHandler.CustomerSessionOptionName)] CustomerSession session,
        CancellationToken cancellationToken = default);

    [Put("/api/customers/{id}")]
    Task<IApiResponse> UpdateCustomerAsync(
        Guid id,
        [Body] CustomerRequest request,
        [Header("If-Match")] string versionTag,
        [Property(ClerkBearerTokenHandler.CustomerSessionOptionName)] CustomerSession session,
        CancellationToken cancellationToken = default);

    [Delete("/api/customers/{id}")]
    Task<IApiResponse> DeleteCustomerAsync(
        Guid id,
        [Property(ClerkBearerTokenHandler.CustomerSessionOptionName)] CustomerSession session,
        CancellationToken cancellationToken = default);
}
