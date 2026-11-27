using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EpsilonWebApp.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EpsilonWebApp.IntegrationTests.Authentication;

public sealed class ClerkSigningKeyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Verification_refreshes_keys_when_Clerk_rotates_them(bool useDirectJwks)
    {
        using var metadata = new ClerkMetadataHandler();
        await using var baseFactory = new TestWebApplicationFactory(useStaticClerkConfiguration: false);
        await using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Clerk:UseDirectJwks"] = useDirectJwks.ToString() }));
            builder.ConfigureTestServices(services =>
                services.Configure<JwtBearerOptions>(TestClerkJwt.Scheme,
                    options => options.BackchannelHttpHandler = metadata));
        });
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EpsilonWebApp.Infrastructure.AppDbContext>();
            await db.Database.EnsureCreatedAsync(cancellationToken);
        }
        TestClerkJwt.Authenticate(client);
        using var first = await client.GetAsync("/api/customers", cancellationToken);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(!useDirectJwks, metadata.DiscoveryRequests > 0);

        metadata.Rotate();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", TestClerkJwt.Create(rotatedKey: true));
        var status = HttpStatusCode.Unauthorized;
        for (var attempt = 0; attempt < 40 && status == HttpStatusCode.Unauthorized; attempt++)
        {
            using var response = await client.GetAsync("/api/customers", cancellationToken);
            status = response.StatusCode;
            if (status == HttpStatusCode.Unauthorized)
                await Task.Delay(TimeSpan.FromMilliseconds(125), cancellationToken);
        }

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.True(metadata.JwksRequests >= 2);
    }

    private sealed class ClerkMetadataHandler : HttpMessageHandler
    {
        private const string JwksPath = "/.well-known/jwks.json";
        private int _discoveryRequests;
        private int _jwksRequests;
        private int _rotated;

        public int DiscoveryRequests => Volatile.Read(ref _discoveryRequests);
        public int JwksRequests => Volatile.Read(ref _jwksRequests);

        public void Rotate() => Volatile.Write(ref _rotated, 1);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(TestClerkJwt.Issuer, request.RequestUri!.GetLeftPart(UriPartial.Authority));
            var response = new HttpResponseMessage(HttpStatusCode.OK);
            if (request.RequestUri.AbsolutePath == "/.well-known/openid-configuration")
            {
                Interlocked.Increment(ref _discoveryRequests);
                response.Content = JsonContent.Create(new
                {
                    issuer = TestClerkJwt.Issuer,
                    jwks_uri = TestClerkJwt.Issuer + JwksPath
                });
            }
            else
            {
                Assert.Equal(JwksPath, request.RequestUri.AbsolutePath);
                Interlocked.Increment(ref _jwksRequests);
                var key = TestClerkJwt.CreatePublicJwk(Volatile.Read(ref _rotated) == 1);
                response.Content = JsonContent.Create(new
                {
                    keys = new[] { new { kid = key.Kid, kty = key.Kty, use = key.Use, alg = key.Alg, n = key.N, e = key.E } }
                });
            }

            return Task.FromResult(response);
        }
    }
}
