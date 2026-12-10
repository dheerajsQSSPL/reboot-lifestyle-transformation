using System.Net;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using REBOOT.Infrastructure.Persistence;

namespace REBOOT.Tests;

public sealed class HealthEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Health_endpoint_reports_healthy_without_connecting_to_sql_server()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/health", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(
            responseStream,
            cancellationToken: cancellationToken);
        Assert.Equal("Healthy", document.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Swagger_document_lists_the_health_endpoint_in_development()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/swagger/v1/swagger.json", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var document = await response.Content.ReadAsStringAsync(cancellationToken);
        Assert.Contains("/api/health", document, StringComparison.Ordinal);
    }

    [Fact]
    public void Infrastructure_registers_the_sql_server_provider_without_opening_a_connection()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<RebootDbContext>();

        Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", dbContext.Database.ProviderName);
    }

    [Fact]
    public void Test_host_uses_ephemeral_data_protection()
    {
        Assert.IsType<EphemeralDataProtectionProvider>(
            factory.Services.GetRequiredService<IDataProtectionProvider>());
    }
}

public class ApiFactory : WebApplicationFactory<Program>
{
    protected string TestSigningKey { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:SigningKey"] = TestSigningKey,
                ["Jwt:Issuer"] = "REBOOT.Tests",
                ["Jwt:Audience"] = "REBOOT.Tests.Frontend",
                ["Jwt:LifetimeMinutes"] = "30"
            }));
        builder.ConfigureServices(ConfigureTestServices);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDataProtectionProvider>();
            services.AddSingleton<IDataProtectionProvider, EphemeralDataProtectionProvider>();
            services.Configure<KeyManagementOptions>(options => options.XmlRepository = new InMemoryXmlRepository());
        });
    }

    public HttpClient CreateSecureClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true
        });
        client.DefaultRequestHeaders.Add("Origin", "https://localhost:5173");
        return client;
    }

    protected virtual void ConfigureTestServices(IServiceCollection services) { }
}

internal sealed class InMemoryXmlRepository : IXmlRepository
{
    private readonly ConcurrentQueue<XElement> _elements = new();

    public IReadOnlyCollection<XElement> GetAllElements() => _elements.Select(element => new XElement(element)).ToArray();

    public void StoreElement(XElement element, string? friendlyName) => _elements.Enqueue(new XElement(element));
}
