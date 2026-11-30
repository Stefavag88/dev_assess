using EpsilonWebApp.Contracts.Authentication;
using EpsilonWebApp.Contracts.Customers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EpsilonWebApp.Client.Infrastructure.Api;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(BrowserSessionResponse))]
[JsonSerializable(typeof(CustomerResponse))]
[JsonSerializable(typeof(CustomerPageResponse))]
[JsonSerializable(typeof(CustomerRequest))]
internal sealed partial class ApiClientJsonContext : JsonSerializerContext;
