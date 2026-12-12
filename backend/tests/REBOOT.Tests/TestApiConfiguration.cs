using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using REBOOT.Infrastructure.Authentication;

namespace REBOOT.Tests;

internal static class TestApiConfiguration
{
    internal const string SigningKey = "REBOOT.Tests.Only.Signing.Key.Not.For.Production.2026";
    internal const string ApiIssuer = "REBOOT.Tests";
    internal const string ApiAudience = "REBOOT.Tests.Frontend";
    internal const string CoachIssuer = "REBOOT.CoachTests";
    internal const string CoachAudience = "REBOOT.CoachTests.Frontend";
    internal const int LifetimeMinutes = 30;

    internal static void Configure(
        IWebHostBuilder builder,
        string issuer,
        string audience,
        string environment = "Testing")
    {
        builder.UseEnvironment(environment);
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Reboot"] = "Server=localhost;Database=REBOOT_TestOnly;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=1",
            ["Cors:AllowedOrigins:0"] = "https://localhost:5173",
            ["Jwt:SigningKey"] = SigningKey,
            ["Jwt:Issuer"] = issuer,
            ["Jwt:Audience"] = audience,
            ["Jwt:LifetimeMinutes"] = LifetimeMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };

        foreach (var setting in settings)
        {
            builder.UseSetting(setting.Key, setting.Value);
        }
    }

    internal static void AssertJwtSettings(IServiceProvider services, string issuer, string audience)
    {
        var settings = services.GetRequiredService<IOptions<JwtSettings>>().Value;

        Assert.Equal(issuer, settings.Issuer);
        Assert.Equal(audience, settings.Audience);
        Assert.Equal(SigningKey, settings.SigningKey);
        Assert.True(Encoding.UTF8.GetByteCount(settings.SigningKey) >= 32);
        Assert.InRange(settings.LifetimeMinutes, 5, 60);
    }
}
