using System.Net;

namespace REBOOT.Tests;

public sealed class HttpsHostingTests(
    ProductionApiFactory productionFactory,
    DevelopmentApiFactory developmentFactory)
    : IClassFixture<ProductionApiFactory>, IClassFixture<DevelopmentApiFactory>
{
    [Fact]
    public async Task Production_app_service_request_uses_platform_https_and_emits_hsts()
    {
        using var client = productionFactory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://reboot-dmc8htg0fjdsfkdd.centralindia-01.azurewebsites.net"),
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-Forwarded-Proto", "http");

        using var response = await client.GetAsync("/api/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("max-age=2592000", Assert.Single(response.Headers.GetValues("Strict-Transport-Security")));
    }

    [Fact]
    public async Task Development_http_request_keeps_https_redirection_without_hsts()
    {
        using var client = developmentFactory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost"),
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal("https", response.Headers.Location?.Scheme);
        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
    }
}
