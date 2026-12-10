using System.Net;
using System.Net.Http.Json;
using REBOOT.Application.Analytics;
using REBOOT.Application.Challenges;

namespace REBOOT.Tests;

public sealed class AnalyticsTests(InMemoryApiFactory factory) : IClassFixture<InMemoryApiFactory>
{
    [Fact]
    public async Task Dashboard_returns_an_empty_personalized_state_without_fabricated_metrics()
    {
        var ct = TestContext.Current.CancellationToken;
        using var anonymous = factory.CreateSecureClient();
        using var rejected = await anonymous.GetAsync("/api/dashboard/summary", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
        using var client = factory.CreateSecureClient();
        await RegisterAsync(client, ct);
        using var response = await client.GetAsync("/api/dashboard/summary", ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = await response.Content.ReadFromJsonAsync<DashboardSummaryResponse>(ct);
        Assert.NotNull(summary);
        Assert.Null(summary.Challenge);
        Assert.False(summary.HasAssessment);
        Assert.Null(summary.Lifestyle.AverageSleepMinutes);
        Assert.Null(summary.Lifestyle.AverageRecreationalScreenMinutes);
        Assert.Equal(0, summary.Lifestyle.TrackingDays);
        Assert.Equal(7, summary.Lifestyle.DaysWithoutTracking);
        Assert.Empty(summary.RecentTracking);
    }

    [Fact]
    public async Task Analytics_aggregate_only_recorded_values_and_are_scoped_to_the_authenticated_user()
    {
        var ct = TestContext.Current.CancellationToken;
        using var first = factory.CreateSecureClient();
        using var second = factory.CreateSecureClient();
        await RegisterAsync(first, ct);
        await RegisterAsync(second, ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var todayText = today.ToString("yyyy-MM-dd");
        var yesterdayText = today.AddDays(-1).ToString("yyyy-MM-dd");
        using var todayFields = await first.PatchAsJsonAsync("/api/tracking/today", new
        {
            sleepDurationMinutes = 360, mealsRecorded = 2, fruitVegetablesIncluded = true,
            waterCupsEstimate = 6, recreationalScreenTimeMinutes = 90
        }, ct);
        Assert.Equal(HttpStatusCode.OK, todayFields.StatusCode);
        using var oldSleep = await first.PostAsJsonAsync($"/api/tracking/{yesterdayText}/activities", new
        {
            activityType = "walking", durationMinutes = 20, intensity = "light"
        }, ct);
        Assert.Equal(HttpStatusCode.Created, oldSleep.StatusCode);
        using var habit = await first.PutAsJsonAsync($"/api/tracking/{todayText}/habits/reading", new { isCompleted = true }, ct);
        Assert.Equal(HttpStatusCode.OK, habit.StatusCode);

        using var overviewResponse = await first.GetAsync("/api/analytics/overview?period=7d", ct);
        Assert.Equal(HttpStatusCode.OK, overviewResponse.StatusCode);
        var overview = await overviewResponse.Content.ReadFromJsonAsync<AnalyticsOverviewResponse>(ct);
        Assert.NotNull(overview);
        Assert.Equal("7d", overview.Period);
        Assert.Equal(today.AddDays(-6), overview.StartDate);
        Assert.Equal(today, overview.EndDate);
        Assert.Equal(7, overview.Days.Count);
        Assert.Equal(360, overview.Metrics.AverageSleepMinutes);
        Assert.Equal(1, overview.Metrics.SleepRecordedDays);
        Assert.Equal(90, overview.Metrics.AverageRecreationalScreenMinutes);
        Assert.Equal(1, overview.Metrics.ScreenRecordedDays);
        Assert.Equal(20, overview.Metrics.TotalActivityMinutes);
        Assert.Equal(1, overview.Metrics.ActivityDays);
        Assert.Equal(20, overview.Metrics.AverageActivityMinutes);
        Assert.Equal(1, overview.Metrics.NutritionDays);
        Assert.Equal(100d / 7d, overview.Metrics.NutritionConsistencyPercent);
        Assert.Equal(1, overview.Metrics.CompletedHabitEntries);
        Assert.Equal(1, overview.Metrics.HabitEntries);
        Assert.Equal(100, overview.Metrics.HabitCompletionPercent);
        Assert.Null(overview.Days.Single(day => day.Date == today.AddDays(-2)).SleepMinutes);
        Assert.Null(overview.Days.Single(day => day.Date == today.AddDays(-2)).ActivityMinutes);

        using var isolatedResponse = await second.GetAsync("/api/analytics/overview?period=30d", ct);
        var isolated = await isolatedResponse.Content.ReadFromJsonAsync<AnalyticsOverviewResponse>(ct);
        Assert.Equal(0, isolated!.Metrics.TrackingDays);
        Assert.Null(isolated.Metrics.AverageSleepMinutes);
        Assert.Empty(isolated.ActivityBreakdown);
    }

    [Fact]
    public async Task Dashboard_reuses_existing_challenge_progress_and_invalid_periods_are_rejected()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        await RegisterAsync(client, ct);
        using var assessment = await client.PostAsJsonAsync("/api/assessments", ValidAssessment(), ct);
        Assert.Equal(HttpStatusCode.Created, assessment.StatusCode);
        using var started = await client.PostAsync("/api/challenges/start", null, ct);
        Assert.Equal(HttpStatusCode.Created, started.StatusCode);
        var createdChallenge = await started.Content.ReadFromJsonAsync<ChallengeResponse>(ct);
        var firstTask = createdChallenge!.Days[0].Tasks[0];
        using var taskCompletion = await client.PatchAsJsonAsync($"/api/challenges/tasks/{firstTask.Id}/completion", new { isCompleted = true }, ct);
        Assert.Equal(HttpStatusCode.OK, taskCompletion.StatusCode);
        using var dashboardResponse = await client.GetAsync("/api/dashboard/summary", ct);
        var summary = await dashboardResponse.Content.ReadFromJsonAsync<DashboardSummaryResponse>(ct);
        Assert.True(summary!.HasAssessment);
        Assert.NotNull(summary.Challenge);
        Assert.Equal(60, summary.Challenge.TotalTasks);
        Assert.Equal(1, summary.Challenge.CompletedTasks);
        Assert.Equal(2, summary.Challenge.CompletionPercent);
        Assert.Contains(summary.RecentCompletedTasks, task => task.Title == firstTask.Title);
        using var invalid = await client.GetAsync("/api/analytics/overview?period=all", ct);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var challengePeriod = await client.GetAsync("/api/analytics/overview?period=challenge", ct);
        var overview = await challengePeriod.Content.ReadFromJsonAsync<AnalyticsOverviewResponse>(ct);
        Assert.Equal(30, overview!.Days.Count);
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

    private static async Task RegisterAsync(HttpClient client, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Analytics Test User", email = $"{Guid.NewGuid():N}@example.test", password = "Secure analytics passphrase 42!"
        }, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        client.DefaultRequestHeaders.Add("Cookie", cookie.Split(';', 2)[0]);
    }
}
