using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using REBOOT.Infrastructure.Authentication;
using REBOOT.Infrastructure.Persistence;

namespace REBOOT.Tests;

public sealed class AuthenticationEndpointTests(InMemoryApiFactory factory) : IClassFixture<InMemoryApiFactory>
{
    [Fact]
    public async Task Registration_creates_user_with_password_hash_and_sets_http_only_cookie()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        var email = $"{Guid.NewGuid():N}@example.test";
        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Reboot Tester", email, password = "Secure test passphrase 42!"
        }, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("HttpOnly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Secure", cookie, StringComparison.OrdinalIgnoreCase);
        client.DefaultRequestHeaders.Add("Cookie", CookiePair(cookie));
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        Assert.DoesNotContain("PasswordHash", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Secure test passphrase", body, StringComparison.Ordinal);
        using var current = await client.GetAsync("/api/auth/me", cancellationToken);
        Assert.True(current.StatusCode == HttpStatusCode.OK,
            $"Current-user request returned {(int)current.StatusCode}; auth challenge: {string.Join("; ", current.Headers.WwwAuthenticate)}");

        using var scope = factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<RebootDbContext>()
            .Users.SingleAsync(candidate => candidate.Email == email.ToUpperInvariant(), cancellationToken);
        Assert.NotEqual("Secure test passphrase 42!", user.PasswordHash);
        Assert.NotEmpty(user.PasswordHash);
    }

    [Fact]
    public async Task Duplicate_email_registration_returns_conflict_case_insensitively()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        var email = $"{Guid.NewGuid():N}@example.test";
        using var first = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "First User", email, password = "Secure test passphrase 42!"
        }, cancellationToken);
        using var second = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Second User", email = email.ToUpperInvariant(), password = "Another safe passphrase 77!"
        }, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Invalid_registration_input_returns_bad_request()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "X", email = "not-an-email", password = "short"
        }, cancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_succeeds_for_valid_password_and_rejects_invalid_password_generically()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        var email = $"{Guid.NewGuid():N}@example.test";
        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Login Tester", email, password = "Secure test passphrase 42!"
        }, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        using var success = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email, password = "Secure test passphrase 42!"
        }, cancellationToken);
        using var failure = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email, password = "Incorrect passphrase 22!"
        }, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, success.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, failure.StatusCode);
        using var missingUser = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = "missing@example.test", password = "Incorrect passphrase 22!" },
            cancellationToken);
        Assert.Equal(
            await failure.Content.ReadAsStringAsync(cancellationToken),
            await missingUser.Content.ReadAsStringAsync(cancellationToken));
    }

    [Fact]
    public async Task Me_requires_a_valid_authentication_cookie()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var anonymous = factory.CreateSecureClient();
        using var response = await anonymous.GetAsync("/api/auth/me", cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Authentication_cors_allows_credentials_but_health_cors_does_not()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        using var authPreflight = new HttpRequestMessage(HttpMethod.Options, "/api/auth/me");
        authPreflight.Headers.Add("Access-Control-Request-Method", "GET");
        using var authResponse = await client.SendAsync(authPreflight, cancellationToken);

        Assert.Equal("https://localhost:5173", Assert.Single(authResponse.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("true", Assert.Single(authResponse.Headers.GetValues("Access-Control-Allow-Credentials")));

        using var assessmentPreflight = new HttpRequestMessage(HttpMethod.Options, "/api/assessments/me");
        assessmentPreflight.Headers.Add("Access-Control-Request-Method", "GET");
        using var assessmentResponse = await client.SendAsync(assessmentPreflight, cancellationToken);

        Assert.Equal("https://localhost:5173", Assert.Single(assessmentResponse.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("true", Assert.Single(assessmentResponse.Headers.GetValues("Access-Control-Allow-Credentials")));

        using var healthPreflight = new HttpRequestMessage(HttpMethod.Options, "/api/health");
        healthPreflight.Headers.Add("Access-Control-Request-Method", "GET");
        using var healthResponse = await client.SendAsync(healthPreflight, cancellationToken);

        Assert.Equal("https://localhost:5173", Assert.Single(healthResponse.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.False(healthResponse.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task Authentication_post_rejects_untrusted_origin()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        client.DefaultRequestHeaders.Remove("Origin");
        client.DefaultRequestHeaders.Add("Origin", "https://untrusted.example");
        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Blocked User", email = $"{Guid.NewGuid():N}@example.test", password = "Secure test passphrase 42!"
        }, cancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Logout_clears_the_authentication_cookie()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Logout Tester", email = $"{Guid.NewGuid():N}@example.test", password = "Secure test passphrase 42!"
        }, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var authCookie = Assert.Single(registration.Headers.GetValues("Set-Cookie"));
        client.DefaultRequestHeaders.Add("Cookie", CookiePair(authCookie));
        using var logout = await client.PostAsync("/api/auth/logout", null, cancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        client.DefaultRequestHeaders.Remove("Cookie");
        using var current = await client.GetAsync("/api/auth/me", cancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, current.StatusCode);
    }

    private static string CookiePair(string setCookie) => setCookie.Split(';', 2)[0];
}

public sealed class InMemoryApiFactory : ApiFactory
{
    private readonly string _databaseName = $"RebootAuthTests-{Guid.NewGuid():N}";

    protected override void ConfigureTestServices(IServiceCollection services)
    {
        services.RemoveAll<RebootDbContext>();
        services.RemoveAll<DbContextOptions<RebootDbContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<RebootDbContext>>();
        services.AddDbContext<RebootDbContext>(options => options.UseInMemoryDatabase(_databaseName));
        var signingKey = TestSigningKey;
        services.PostConfigure<JwtSettings>(options =>
        {
            options.SigningKey = signingKey;
            options.Issuer = "REBOOT.Tests";
            options.Audience = "REBOOT.Tests.Frontend";
        });
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            options.TokenValidationParameters.IssuerSigningKey =
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
            options.TokenValidationParameters.ValidIssuer = "REBOOT.Tests";
            options.TokenValidationParameters.ValidAudience = "REBOOT.Tests.Frontend";
        });
    }
}
