using EpsilonWebApp.Client.Authentication;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EpsilonWebApp.Client.ApiClients;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(BrowserSessionResponse))]
[JsonSerializable(typeof(CustomerResponse))]
[JsonSerializable(typeof(CustomerPageResponse))]
[JsonSerializable(typeof(CustomerWriteRequest))]
internal sealed partial class ApiClientJsonContext : JsonSerializerContext;
