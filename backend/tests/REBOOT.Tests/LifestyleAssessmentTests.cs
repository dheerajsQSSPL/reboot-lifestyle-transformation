using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using REBOOT.Application.Assessments;

namespace REBOOT.Tests;

public sealed class LifestyleAssessmentTests(InMemoryApiFactory factory) : IClassFixture<InMemoryApiFactory>
{
    [Fact]
    public async Task Authenticated_user_can_create_read_update_and_cannot_create_a_duplicate()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        await RegisterUserAsync(client, cancellationToken);

        using var create = await client.PostAsJsonAsync("/api/assessments", ValidRequest(), cancellationToken);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = await create.Content.ReadFromJsonAsync<LifestyleAssessmentResponse>(cancellationToken);
        Assert.NotNull(created);
        Assert.Equal(7.5m, created.AverageSleepHours);
        Assert.Equal(["improve_sleep", "manage_stress"], created.Goals);

        using var get = await client.GetAsync("/api/assessments/me", cancellationToken);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var retrieved = await get.Content.ReadFromJsonAsync<LifestyleAssessmentResponse>(cancellationToken);
        Assert.Equal(created.Id, retrieved!.Id);

        using var duplicate = await client.PostAsJsonAsync("/api/assessments", ValidRequest(), cancellationToken);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var updatedRequest = ValidRequest() with { AverageSleepHours = 8m };
        using var update = await client.PutAsJsonAsync("/api/assessments/me", updatedRequest, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<LifestyleAssessmentResponse>(cancellationToken);
        Assert.Equal(created.Id, updated!.Id);
        Assert.Equal(8m, updated.AverageSleepHours);
        Assert.True(updated.UpdatedAt >= created.UpdatedAt);
    }

    [Fact]
    public async Task Anonymous_user_cannot_access_assessment_endpoints()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();

        using var get = await client.GetAsync("/api/assessments/me", cancellationToken);
        using var post = await client.PostAsJsonAsync("/api/assessments", ValidRequest(), cancellationToken);
        using var put = await client.PutAsJsonAsync("/api/assessments/me", ValidRequest(), cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, put.StatusCode);
    }

    [Fact]
    public async Task User_cannot_read_or_update_another_users_assessment()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var firstClient = factory.CreateSecureClient();
        using var secondClient = factory.CreateSecureClient();
        await RegisterUserAsync(firstClient, cancellationToken);
        await RegisterUserAsync(secondClient, cancellationToken);
        using var firstCreate = await firstClient.PostAsJsonAsync("/api/assessments", ValidRequest(), cancellationToken);
        Assert.Equal(HttpStatusCode.Created, firstCreate.StatusCode);

        using var secondGet = await secondClient.GetAsync("/api/assessments/me", cancellationToken);
        using var secondUpdate = await secondClient.PutAsJsonAsync(
            "/api/assessments/me",
            ValidRequest() with { AverageSleepHours = 12m }, cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, secondGet.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, secondUpdate.StatusCode);

        using var firstGet = await firstClient.GetAsync("/api/assessments/me", cancellationToken);
        var saved = await firstGet.Content.ReadFromJsonAsync<LifestyleAssessmentResponse>(cancellationToken);
        Assert.Equal(7.5m, saved!.AverageSleepHours);
    }

    [Fact]
    public async Task Invalid_values_and_client_supplied_user_id_are_rejected()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        await RegisterUserAsync(client, cancellationToken);

        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var invalid = JsonSerializer.SerializeToNode(ValidRequest(), jsonOptions)!.AsObject();
        invalid["averageSleepHours"] = 17;
        invalid["sleepQuality"] = "diagnosed";
        invalid["goals"] = JsonSerializer.SerializeToNode(new[] { "improve_sleep", "improve_sleep" }, jsonOptions);
        using var invalidResponse = await client.PostAsJsonAsync("/api/assessments", invalid, cancellationToken);

        var withUserId = JsonSerializer.SerializeToNode(ValidRequest(), jsonOptions)!.AsObject();
        withUserId["userId"] = Guid.NewGuid();
        using var unexpectedResponse = await client.PostAsJsonAsync("/api/assessments", withUserId, cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unexpectedResponse.StatusCode);
    }

    [Fact]
    public async Task Authenticated_write_rejects_an_untrusted_origin()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        await RegisterUserAsync(client, cancellationToken);
        client.DefaultRequestHeaders.Remove("Origin");
        client.DefaultRequestHeaders.Add("Origin", "https://untrusted.example");

        using var response = await client.PostAsJsonAsync("/api/assessments", ValidRequest(), cancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static LifestyleAssessmentRequest ValidRequest() => new()
    {
        AverageSleepHours = 7.5m,
        BedtimeConsistency = "mostly_consistent",
        SleepQuality = "good",
        BedtimeScreenUse = "sometimes",
        ActivityDaysPerWeek = 3,
        ActivityMinutesPerSession = 30,
        DailyMovement = "some_movement",
        ExerciseExperience = "returning",
        MealRegularity = "usually_regular",
        FruitVegetableFrequency = "1_to_2_daily",
        WaterCupsPerDay = 6,
        FoodHabitChallenge = "time",
        RecreationalScreenHours = 4m,
        SocialMediaFrequency = "daily",
        PhoneBeforeSleep = "sometimes",
        ScreenControlDifficulty = "a_little",
        SelfReportedStress = "moderate",
        RelaxationFrequency = "weekly",
        PerceivedStressManagement = "mostly_manageable",
        Goals = ["improve_sleep", "manage_stress"]
    };

    private static async Task RegisterUserAsync(HttpClient client, CancellationToken cancellationToken)
    {
        using var registration = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Assessment Test User",
            email = $"{Guid.NewGuid():N}@example.test",
            password = "Secure assessment passphrase 42!"
        }, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var cookie = Assert.Single(registration.Headers.GetValues("Set-Cookie"));
        client.DefaultRequestHeaders.Add("Cookie", cookie.Split(';', 2)[0]);
    }
}

public sealed class LifestyleAssessmentValidatorTests
{
    [Fact]
    public void Validator_accepts_valid_answers_and_multiple_goals()
    {
        var errors = LifestyleAssessmentValidator.Validate(new LifestyleAssessmentRequest
        {
            AverageSleepHours = 7.5m,
            BedtimeConsistency = "mostly_consistent",
            SleepQuality = "good",
            BedtimeScreenUse = "sometimes",
            ActivityDaysPerWeek = 3,
            ActivityMinutesPerSession = 30,
            DailyMovement = "some_movement",
            ExerciseExperience = "returning",
            MealRegularity = "usually_regular",
            FruitVegetableFrequency = "1_to_2_daily",
            WaterCupsPerDay = 6,
            FoodHabitChallenge = "time",
            RecreationalScreenHours = 4,
            SocialMediaFrequency = "daily",
            PhoneBeforeSleep = "sometimes",
            ScreenControlDifficulty = "a_little",
            SelfReportedStress = "moderate",
            RelaxationFrequency = "weekly",
            PerceivedStressManagement = "mostly_manageable",
            Goals = ["improve_sleep", "manage_stress"]
        });

        Assert.Empty(errors);
    }

    [Fact]
    public void Validator_rejects_missing_answers_out_of_range_values_and_unknown_options()
    {
        var errors = LifestyleAssessmentValidator.Validate(new LifestyleAssessmentRequest
        {
            AverageSleepHours = 0,
            ActivityDaysPerWeek = 8,
            ActivityMinutesPerSession = -1,
            WaterCupsPerDay = 25,
            RecreationalScreenHours = 19,
            SleepQuality = "clinical_diagnosis",
            Goals = ["unlisted_goal"]
        });

        Assert.Contains(nameof(LifestyleAssessmentRequest.AverageSleepHours), errors.Keys);
        Assert.Contains(nameof(LifestyleAssessmentRequest.ActivityDaysPerWeek), errors.Keys);
        Assert.Contains(nameof(LifestyleAssessmentRequest.WaterCupsPerDay), errors.Keys);
        Assert.Contains(nameof(LifestyleAssessmentRequest.BedtimeConsistency), errors.Keys);
        Assert.Contains(nameof(LifestyleAssessmentRequest.Goals), errors.Keys);
    }
}
