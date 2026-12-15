using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace REBOOT.Tests;

public sealed class ProductionConfigurationTests(ProductionApiFactory factory)
    : IClassFixture<ProductionApiFactory>
{
    private const string AppServiceHostname =
        "reboot-dmc8htg0fjdsfkdd.centralindia-01.azurewebsites.net";

    [Fact]
    public void Production_allowed_hosts_contains_the_verified_app_service_hostname()
    {
        var configuration = factory.Services.GetRequiredService<IConfiguration>();

        Assert.Equal(AppServiceHostname, configuration["AllowedHosts"]);
    }

    [Fact]
    public void Production_https_termination_is_enabled_only_for_the_configured_app_service_boundary()
    {
        var configuration = factory.Services.GetRequiredService<IConfiguration>();

        Assert.True(configuration.GetValue<bool>("Hosting:AppServiceEnforcesHttps"));
    }
}

public sealed class ProductionApiFactory : ApiFactory
{
    protected override string TestEnvironment => "Production";
}
