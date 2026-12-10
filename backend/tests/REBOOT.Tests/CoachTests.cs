using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using REBOOT.Application.Coach;
using REBOOT.Infrastructure.Authentication;
using REBOOT.Infrastructure.Coach;
using REBOOT.Infrastructure.Persistence;

namespace REBOOT.Tests;

public sealed class CoachTests
{
    [Fact]
    public async Task Anonymous_access_is_rejected_and_default_consent_uses_local_fallback_only()
    {
        using var factory = new CoachApiFactory();
        using var anonymous = factory.CreateSecureClient();
        using var denied = await anonymous.GetAsync("/api/coach/status");
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);

        using var client = factory.CreateSecureClient();
        var identity = await RegisterAsync(client);
        using var statusResponse = await client.GetAsync("/api/coach/status");
        var status = await statusResponse.Content.ReadFromJsonAsync<CoachStatusResponse>();
        Assert.Equal("Test provider", status!.Provider);
        Assert.True(status.IsConfigured);
        Assert.False(status.ConsentGranted);

        using var chatResponse = await client.PostAsJsonAsync("/api/coach/chat", new { message = "How can I build a sleep routine?" });
        var chat = await chatResponse.Content.ReadFromJsonAsync<CoachReplyResponse>();
        Assert.Equal(HttpStatusCode.OK, chatResponse.StatusCode);
        Assert.Equal("deterministic", chat!.Source);
        Assert.False(chat.ContextSharedWithProvider);
        Assert.Contains("haven’t sent", chat.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, factory.Provider.CallCount);

        using var suggestionsResponse = await client.GetAsync("/api/coach/daily-suggestions");
        var suggestions = await suggestionsResponse.Content.ReadFromJsonAsync<CoachReplyResponse>();
        Assert.Equal("deterministic", suggestions!.Source);
        Assert.Equal(0, factory.Provider.CallCount);
        Assert.DoesNotContain(identity.Email, factory.Provider.LastInput ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Explicit_consent_sends_only_bounded_relevant_context_and_withdrawal_stops_later_sharing()
    {
        using var factory = new CoachApiFactory();
        using var client = factory.CreateSecureClient();
        var identity = await RegisterAsync(client);
        using var assessmentResponse = await client.PostAsJsonAsync("/api/assessments", ValidAssessment());
        Assert.Equal(HttpStatusCode.Created, assessmentResponse.StatusCode);
        using var challengeResponse = await client.PostAsync("/api/challenges/start", null);
        Assert.Equal(HttpStatusCode.Created, challengeResponse.StatusCode);
        using var trackingResponse = await client.PatchAsJsonAsync("/api/tracking/today", new { sleepDurationMinutes = 420 });
        Assert.Equal(HttpStatusCode.OK, trackingResponse.StatusCode);

        using var consentResponse = await client.PutAsJsonAsync("/api/coach/consent", new { isGranted = true });
        var consent = await consentResponse.Content.ReadFromJsonAsync<CoachConsentResponse>();
        Assert.Equal(HttpStatusCode.OK, consentResponse.StatusCode);
        Assert.True(consent!.IsGranted);
        Assert.Equal("v1", consent.PolicyVersion);
        Assert.NotNull(consent.UpdatedAt);

        using var chatResponse = await client.PostAsJsonAsync("/api/coach/chat", new { message = "How can I make my sleep routine steadier?" });
        var chat = await chatResponse.Content.ReadFromJsonAsync<CoachReplyResponse>();
        Assert.Equal("ai", chat!.Source);
        Assert.True(chat.ContextSharedWithProvider);
        Assert.Equal(1, factory.Provider.CallCount);
        Assert.Contains(identity.Goal, factory.Provider.LastInput, StringComparison.Ordinal);
        Assert.DoesNotContain("increase_activity", factory.Provider.LastInput, StringComparison.Ordinal);
        Assert.Contains("averageSleepHours", factory.Provider.LastInput, StringComparison.Ordinal);
        Assert.Contains("sleepRecordedDays", factory.Provider.LastInput, StringComparison.Ordinal);
        Assert.DoesNotContain("currentDay", factory.Provider.LastInput, StringComparison.Ordinal);
        Assert.Contains("averageRecreationalScreenMinutes\":null", factory.Provider.LastInput, StringComparison.Ordinal);
        Assert.DoesNotContain(identity.Email, factory.Provider.LastInput, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(identity.Id, factory.Provider.LastInput, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("passwordHash", factory.Provider.LastInput, StringComparison.OrdinalIgnoreCase);

        using var withdrawResponse = await client.PutAsJsonAsync("/api/coach/consent", new { isGranted = false });
        var withdrawn = await withdrawResponse.Content.ReadFromJsonAsync<CoachConsentResponse>();
        Assert.False(withdrawn!.IsGranted);
        using var afterWithdrawal = await client.PostAsJsonAsync("/api/coach/chat", new { message = "How can I keep the routine small?" });
        var fallback = await afterWithdrawal.Content.ReadFromJsonAsync<CoachReplyResponse>();
        Assert.Equal("deterministic", fallback!.Source);
        Assert.False(fallback.ContextSharedWithProvider);
        Assert.Equal(1, factory.Provider.CallCount);
    }

    [Fact]
    public async Task Medical_and_crisis_requests_are_intercepted_without_provider_calls()
    {
        using var factory = new CoachApiFactory();
        using var client = factory.CreateSecureClient();
        await RegisterAsync(client);
        using var consent = await client.PutAsJsonAsync("/api/coach/consent", new { isGranted = true });
        Assert.Equal(HttpStatusCode.OK, consent.StatusCode);

        using var medicalResponse = await client.PostAsJsonAsync("/api/coach/chat", new { message = "Can you diagnose diabetes from these symptoms?" });
        var medical = await medicalResponse.Content.ReadFromJsonAsync<CoachReplyResponse>();
        Assert.Equal("safety", medical!.Source);
        Assert.Contains("qualified health professional", medical.Message, StringComparison.OrdinalIgnoreCase);
        using var crisisResponse = await client.PostAsJsonAsync("/api/coach/chat", new { message = "I want to hurt myself" });
        var crisis = await crisisResponse.Content.ReadFromJsonAsync<CoachReplyResponse>();
        Assert.Equal("safety", crisis!.Source);
        Assert.Contains("immediate support", crisis.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, factory.Provider.CallCount);
    }

    [Fact]
    public async Task Invalid_messages_periods_and_missing_consent_are_handled_safely()
    {
        using var factory = new CoachApiFactory();
        using var client = factory.CreateSecureClient();
        await RegisterAsync(client);
        using var empty = await client.PostAsJsonAsync("/api/coach/chat", new { message = " " });
        using var tooLong = await client.PostAsJsonAsync("/api/coach/chat", new { message = new string('a', 2001) });
        using var invalidPeriod = await client.PostAsJsonAsync("/api/coach/progress-summary", new { period = "all" });
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidPeriod.StatusCode);

        using var summaryResponse = await client.PostAsJsonAsync("/api/coach/progress-summary", new { period = "7d" });
        var summary = await summaryResponse.Content.ReadFromJsonAsync<CoachReplyResponse>();
        Assert.Equal("deterministic", summary!.Source);
        Assert.False(summary.ContextSharedWithProvider);
        Assert.Contains("No personal records were shared", summary.Message, StringComparison.Ordinal);
        Assert.Equal(0, factory.Provider.CallCount);
    }

    [Fact]
    public async Task Provider_failures_return_a_safe_fallback_and_report_that_context_was_sent()
    {
        using var factory = new CoachApiFactory();
        factory.Provider.FailRequests = true;
        using var client = factory.CreateSecureClient();
        await RegisterAsync(client);
        using var consent = await client.PutAsJsonAsync("/api/coach/consent", new { isGranted = true });
        using var response = await client.GetAsync("/api/coach/daily-suggestions");
        var result = await response.Content.ReadFromJsonAsync<CoachReplyResponse>();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("deterministic", result!.Source);
        Assert.True(result.ContextSharedWithProvider);
        Assert.DoesNotContain("upstream", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(1, factory.Provider.CallCount);
    }

    [Fact]
    public async Task Context_isolated_to_the_authenticated_user()
    {
        using var factory = new CoachApiFactory();
        using var userA = factory.CreateSecureClient();
        using var userB = factory.CreateSecureClient();
        await RegisterAsync(userA);
        await RegisterAsync(userB);
        using var tracking = await userB.PatchAsJsonAsync("/api/tracking/today", new { sleepDurationMinutes = 555 });
        Assert.Equal(HttpStatusCode.OK, tracking.StatusCode);
        using var consent = await userA.PutAsJsonAsync("/api/coach/consent", new { isGranted = true });
        Assert.Equal(HttpStatusCode.OK, consent.StatusCode);

        using var response = await userA.PostAsJsonAsync("/api/coach/chat", new { message = "How can I make my sleep routine steadier?" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("averageSleepMinutes\":null", factory.Provider.LastInput, StringComparison.Ordinal);
        Assert.DoesNotContain("555", factory.Provider.LastInput, StringComparison.Ordinal);
    }

    private static object ValidAssessment() => new
    {
        averageSleepHours = 7.5m, bedtimeConsistency = "varies", sleepQuality = "good", bedtimeScreenUse = "often",
        activityDaysPerWeek = 1, activityMinutesPerSession = 20, dailyMovement = "some_movement", exerciseExperience = "new",
        mealRegularity = "sometimes_irregular", fruitVegetableFrequency = "less_than_daily", waterCupsPerDay = 4,
        foodHabitChallenge = "planning", recreationalScreenHours = 5m, socialMediaFrequency = "daily", phoneBeforeSleep = "often",
        screenControlDifficulty = "somewhat", selfReportedStress = "high", relaxationFrequency = "never",
        perceivedStressManagement = "difficult", goals = new[] { "improve_sleep", "increase_activity" }
    };

    private static async Task<RegisteredIdentity> RegisterAsync(HttpClient client)
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Coach Test User", email, password = "Secure coach passphrase 42!"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        client.DefaultRequestHeaders.Add("Cookie", cookie.Split(';', 2)[0]);
        using var json = await response.Content.ReadFromJsonAsync<JsonDocument>();
        return new RegisteredIdentity(json!.RootElement.GetProperty("id").GetString()!, email, "improve_sleep");
    }

    private sealed record RegisteredIdentity(string Id, string Email, string Goal);
}

public sealed class FakeCoachProvider : ICoachProvider
{
    public string ProviderName => "Test provider";
    public bool IsConfigured { get; set; } = true;
    public bool FailRequests { get; set; }
    public int CallCount { get; private set; }
    public string LastInput { get; private set; } = string.Empty;
    public string LastInstructions { get; private set; } = string.Empty;

    public Task<CoachProviderResult> GenerateAsync(string instructions, string input, CancellationToken cancellationToken)
    {
        CallCount++;
        LastInstructions = instructions;
        LastInput = input;
        return Task.FromResult(FailRequests
            ? CoachProviderResult.Failure("provider_unavailable")
            : CoachProviderResult.Success("Try one small, comfortable step that fits your day."));
    }
}

public sealed class CoachApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"RebootCoachTests-{Guid.NewGuid():N}";
    private readonly string _signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    public FakeCoachProvider Provider { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:SigningKey"] = _signingKey,
            ["Jwt:Issuer"] = "REBOOT.CoachTests",
            ["Jwt:Audience"] = "REBOOT.CoachTests.Frontend"
        }));
        builder.ConfigureServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.RemoveAll<RebootDbContext>();
            services.RemoveAll<DbContextOptions<RebootDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<RebootDbContext>>();
            services.AddDbContext<RebootDbContext>(options => options.UseInMemoryDatabase(_databaseName));
            services.RemoveAll<ICoachProvider>();
            services.AddSingleton<ICoachProvider>(Provider);
            var signingKey = _signingKey;
            services.PostConfigure<JwtSettings>(options =>
            {
                options.SigningKey = signingKey;
                options.Issuer = "REBOOT.CoachTests";
                options.Audience = "REBOOT.CoachTests.Frontend";
            });
            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.TokenValidationParameters.IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
                options.TokenValidationParameters.ValidIssuer = "REBOOT.CoachTests";
                options.TokenValidationParameters.ValidAudience = "REBOOT.CoachTests.Frontend";
            });
        });
    }

    public HttpClient CreateSecureClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });
        client.DefaultRequestHeaders.Add("Origin", "https://localhost:5173");
        return client;
    }
}

public sealed class OpenAiResponsesProviderTests
{
    [Fact]
    public async Task Parses_successful_responses_api_text_and_uses_configured_model()
    {
        using var handler = new StubHttpHandler((request, _) =>
        {
            Assert.Equal("https://api.openai.com/v1/responses", request.RequestUri!.ToString());
            Assert.Equal("Bearer provider-test-secret", request.Headers.Authorization!.ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"output\":[{\"content\":[{\"type\":\"output_text\",\"text\":\"A small routine may help.\"}]}]}")
            });
        });
        var provider = CreateProvider(handler);
        var result = await provider.GenerateAsync("instructions", "input", CancellationToken.None);
        Assert.True(result.IsSuccess);
        Assert.Equal("A small routine may help.", result.Message);
        Assert.Contains("test-model", handler.Body);
        Assert.DoesNotContain("provider-test-secret", handler.Body);
    }

    [Fact]
    public async Task Empty_and_malformed_responses_are_rejected()
    {
        using var emptyHandler = new StubHttpHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"output\":[]}") }));
        var empty = await CreateProvider(emptyHandler).GenerateAsync("instructions", "input", CancellationToken.None);
        Assert.False(empty.IsSuccess);
        Assert.Equal("provider_response_empty", empty.FailureCode);

        using var malformedHandler = new StubHttpHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{malformed") }));
        var malformed = await CreateProvider(malformedHandler).GenerateAsync("instructions", "input", CancellationToken.None);
        Assert.Equal("provider_response_malformed", malformed.FailureCode);

        using var unexpectedHandler = new StubHttpHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"output\":[null]}") }));
        var unexpected = await CreateProvider(unexpectedHandler).GenerateAsync("instructions", "input", CancellationToken.None);
        Assert.Equal("provider_response_malformed", unexpected.FailureCode);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "provider_rate_limited")]
    [InlineData(HttpStatusCode.Unauthorized, "provider_authentication")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "provider_unavailable")]
    public async Task Provider_http_errors_are_mapped_without_returning_provider_bodies(HttpStatusCode status, string failureCode)
    {
        using var handler = new StubHttpHandler((_, _) => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent("private upstream detail") }));
        var result = await CreateProvider(handler).GenerateAsync("instructions", "input", CancellationToken.None);
        Assert.False(result.IsSuccess);
        Assert.Equal(failureCode, result.FailureCode);
        Assert.Null(result.Message);
    }

    [Fact]
    public async Task Provider_timeout_and_missing_configuration_are_safe()
    {
        using var timeoutHandler = new StubHttpHandler((_, _) => Task.FromException<HttpResponseMessage>(new TaskCanceledException()));
        var timeout = await CreateProvider(timeoutHandler).GenerateAsync("instructions", "input", CancellationToken.None);
        Assert.Equal("provider_timeout", timeout.FailureCode);

        using var unusedHandler = new StubHttpHandler((_, _) => throw new Xunit.Sdk.XunitException("The provider must not be called when configuration is incomplete."));
        var missing = new OpenAiResponsesProvider(new HttpClient(unusedHandler), Options.Create(new LlmSettings { Provider = "OpenAI", Model = "", ApiKey = "" }));
        Assert.False(missing.IsConfigured);
        Assert.Equal("not_configured", (await missing.GenerateAsync("instructions", "input", CancellationToken.None)).FailureCode);
    }

    private static OpenAiResponsesProvider CreateProvider(StubHttpHandler handler) => new(
        new HttpClient(handler), Options.Create(new LlmSettings { Provider = "OpenAI", Model = "test-model", ApiKey = "provider-test-secret" }));

    private sealed class StubHttpHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> response) : HttpMessageHandler
    {
        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return await response(request, cancellationToken);
        }
    }
}
