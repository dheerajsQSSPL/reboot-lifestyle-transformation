using System.Net;
using Microsoft.AspNetCore.Hosting;

namespace REBOOT.Tests;

public sealed class StaticFrontendHostingTests(StaticFrontendApiFactory factory)
    : IClassFixture<StaticFrontendApiFactory>
{
    [Fact]
    public async Task Root_serves_the_frontend_index()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("REBOOT test shell", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task React_route_serves_the_frontend_index()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/dashboard");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("REBOOT test shell", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Existing_static_asset_is_served()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/assets/test-asset.js");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/javascript", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("static asset fixture", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Missing_static_asset_returns_not_found_instead_of_the_spa_shell()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/assets/missing.js");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("REBOOT test shell", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_api_route_returns_not_found_instead_of_the_spa_shell()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/not-a-route");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("REBOOT test shell", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Health_and_authentication_routes_remain_api_endpoints()
    {
        using var client = factory.CreateSecureClient();

        using var healthResponse = await client.GetAsync("/api/health");
        using var logoutResponse = await client.PostAsync("/api/auth/logout", content: null);

        Assert.Equal(HttpStatusCode.OK, healthResponse.StatusCode);
        Assert.Equal("application/json", healthResponse.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        var authCookie = Assert.Single(logoutResponse.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("reboot_auth=", authCookie, StringComparison.Ordinal);
        Assert.Contains("path=/api", authCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", authCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", authCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", authCookie, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class StaticFrontendApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseWebRoot(Path.Combine(AppContext.BaseDirectory, "TestWebRoot"));
    }
}
