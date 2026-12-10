using System.Net;
using System.Net.Http.Json;
using REBOOT.Application.Challenges;
using REBOOT.Application.Tracking;

namespace REBOOT.Tests;

public sealed class DailyTrackingTests(InMemoryApiFactory factory) : IClassFixture<InMemoryApiFactory>
{
    [Fact]
    public async Task Tracking_is_authenticated_and_today_returns_UTC_empty_state()
    {
        var ct = TestContext.Current.CancellationToken;
        using var anonymous = factory.CreateSecureClient();
        using var anonymousRead = await anonymous.GetAsync("/api/tracking/today", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousRead.StatusCode);

        using var client = factory.CreateSecureClient();
        await RegisterAsync(client, ct);
        using var todayResponse = await client.GetAsync("/api/tracking/today", ct);
        Assert.Equal(HttpStatusCode.OK, todayResponse.StatusCode);
        var today = await todayResponse.Content.ReadFromJsonAsync<TrackingTodayResponse>(ct);
        Assert.NotNull(today);
        Assert.Null(today.Tracking);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), today.TrackingDate);
    }

    [Fact]
    public async Task User_can_partially_update_today_and_clear_optional_fields()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        await RegisterAsync(client, ct);

        using var first = await client.PatchAsJsonAsync("/api/tracking/today", new
        {
            sleepDurationMinutes = 420, sleepQuality = "good"
        }, ct);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var saved = await first.Content.ReadFromJsonAsync<DailyTrackingResponse>(ct);
        Assert.Equal(420, saved!.SleepDurationMinutes);
        Assert.Equal("good", saved.SleepQuality);
        Assert.False(saved.Categories.Nutrition);

        using var second = await client.PatchAsJsonAsync("/api/tracking/today", new { mealsRecorded = 2 }, ct);
        var partial = await second.Content.ReadFromJsonAsync<DailyTrackingResponse>(ct);
        Assert.Equal(420, partial!.SleepDurationMinutes);
        Assert.Equal(2, partial.MealsRecorded);

        using var clear = await client.PatchAsJsonAsync("/api/tracking/today", new { clearFields = new[] { "sleepQuality" } }, ct);
        var cleared = await clear.Content.ReadFromJsonAsync<DailyTrackingResponse>(ct);
        Assert.Null(cleared!.SleepQuality);
        Assert.Equal(420, cleared.SleepDurationMinutes);
        using var history = await client.GetAsync("/api/tracking/history?page=1&pageSize=100", ct);
        var records = await history.Content.ReadFromJsonAsync<TrackingHistoryResponse>(ct);
        Assert.Single(records!.Records);
    }

    [Fact]
    public async Task User_can_add_remove_activities_and_complete_or_undo_predefined_habits()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        await RegisterAsync(client, ct);
        var date = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");

        using var firstActivity = await client.PostAsJsonAsync($"/api/tracking/{date}/activities", new
        {
            activityType = "walking", durationMinutes = 25, intensity = "light"
        }, ct);
        using var secondActivity = await client.PostAsJsonAsync($"/api/tracking/{date}/activities", new
        {
            activityType = "yoga", durationMinutes = 30, intensity = (string?)null
        }, ct);
        Assert.Equal(HttpStatusCode.Created, firstActivity.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondActivity.StatusCode);
        var record = await secondActivity.Content.ReadFromJsonAsync<DailyTrackingResponse>(ct);
        Assert.Equal(2, record!.Activities.Count);
        var firstId = (await firstActivity.Content.ReadFromJsonAsync<DailyTrackingResponse>(ct))!.Activities[0].Id;

        using var habit = await client.PutAsJsonAsync($"/api/tracking/{date}/habits/reading", new { isCompleted = true }, ct);
        var withHabit = await habit.Content.ReadFromJsonAsync<DailyTrackingResponse>(ct);
        Assert.True(withHabit!.Habits.Single(entry => entry.Code == "reading").IsCompleted);
        using var undoHabit = await client.PutAsJsonAsync($"/api/tracking/{date}/habits/reading", new { isCompleted = false }, ct);
        var undone = await undoHabit.Content.ReadFromJsonAsync<DailyTrackingResponse>(ct);
        Assert.False(undone!.Habits.Single(entry => entry.Code == "reading").IsCompleted);
        Assert.Single(undone.Habits);

        using var remove = await client.DeleteAsync($"/api/tracking/{date}/activities/{firstId}", ct);
        Assert.Equal(HttpStatusCode.OK, remove.StatusCode);
        var remaining = await remove.Content.ReadFromJsonAsync<DailyTrackingResponse>(ct);
        Assert.Single(remaining!.Activities);
    }

    [Fact]
    public async Task Invalid_values_foreign_records_future_dates_and_unbounded_history_are_rejected()
    {
        var ct = TestContext.Current.CancellationToken;
        using var first = factory.CreateSecureClient();
        using var second = factory.CreateSecureClient();
        await RegisterAsync(first, ct);
        await RegisterAsync(second, ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");

        using var invalidSleep = await first.PatchAsJsonAsync("/api/tracking/today", new { sleepDurationMinutes = 1441 }, ct);
        using var invalidActivity = await first.PostAsJsonAsync($"/api/tracking/{today}/activities", new
        {
            activityType = "swimming", durationMinutes = 0, intensity = "extreme"
        }, ct);
        using var invalidMeals = await first.PatchAsJsonAsync("/api/tracking/today", new { mealsRecorded = 13 }, ct);
        using var invalidWater = await first.PatchAsJsonAsync("/api/tracking/today", new { waterCupsEstimate = 25 }, ct);
        using var invalidScreenTime = await first.PatchAsJsonAsync("/api/tracking/today", new { recreationalScreenTimeMinutes = 1081 }, ct);
        using var invalidHabit = await first.PutAsJsonAsync($"/api/tracking/{today}/habits/unlisted", new { isCompleted = true }, ct);
        using var invalidPage = await first.GetAsync("/api/tracking/history?page=1&pageSize=101", ct);
        Assert.Equal(HttpStatusCode.BadRequest, invalidSleep.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidActivity.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidMeals.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidWater.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidScreenTime.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidHabit.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);

        using var activity = await first.PostAsJsonAsync($"/api/tracking/{today}/activities", new
        {
            activityType = "walking", durationMinutes = 15, intensity = (string?)null
        }, ct);
        var saved = await activity.Content.ReadFromJsonAsync<DailyTrackingResponse>(ct);
        using var hiddenDate = await second.GetAsync($"/api/tracking/{today}", ct);
        using var hiddenActivity = await second.DeleteAsync($"/api/tracking/{today}/activities/{saved!.Activities[0].Id}", ct);
        using var independentHabit = await second.PutAsJsonAsync($"/api/tracking/{today}/habits/walking", new { isCompleted = true }, ct);
        Assert.Equal(HttpStatusCode.NotFound, hiddenDate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, hiddenActivity.StatusCode);
        Assert.Equal(HttpStatusCode.OK, independentHabit.StatusCode);
        using var ownRecord = await first.GetAsync($"/api/tracking/{today}", ct);
        var firstUserRecord = await ownRecord.Content.ReadFromJsonAsync<DailyTrackingResponse>(ct);
        Assert.Empty(firstUserRecord!.Habits);

        var future = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1).ToString("yyyy-MM-dd");
        using var futureRead = await first.GetAsync($"/api/tracking/{future}", ct);
        Assert.Equal(HttpStatusCode.BadRequest, futureRead.StatusCode);
    }

    [Fact]
    public async Task Tracking_does_not_change_challenge_task_progress_and_history_is_bounded()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        await RegisterAsync(client, ct);
        using var assessment = await client.PostAsJsonAsync("/api/assessments", ValidAssessment(), ct);
        Assert.Equal(HttpStatusCode.Created, assessment.StatusCode);
        using var started = await client.PostAsync("/api/challenges/start", null, ct);
        var challenge = await started.Content.ReadFromJsonAsync<ChallengeResponse>(ct);
        using var tracking = await client.PatchAsJsonAsync("/api/tracking/today", new { recreationalScreenTimeMinutes = 95 }, ct);
        Assert.Equal(HttpStatusCode.OK, tracking.StatusCode);
        using var habit = await client.PutAsJsonAsync($"/api/tracking/{DateOnly.FromDateTime(DateTime.UtcNow):yyyy-MM-dd}/habits/walking", new { isCompleted = true }, ct);
        Assert.Equal(HttpStatusCode.OK, habit.StatusCode);
        using var current = await client.GetAsync("/api/challenges/current", ct);
        var after = await current.Content.ReadFromJsonAsync<ChallengeResponse>(ct);
        Assert.Equal(challenge!.Progress, after!.Progress);

        using var history = await client.GetAsync("/api/tracking/history?page=1&pageSize=1", ct);
        var page = await history.Content.ReadFromJsonAsync<TrackingHistoryResponse>(ct);
        Assert.Single(page!.Records);
        Assert.False(page.HasMore);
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
            fullName = "Tracking Test User", email = $"{Guid.NewGuid():N}@example.test", password = "Secure tracking passphrase 42!"
        }, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        client.DefaultRequestHeaders.Add("Cookie", cookie.Split(';', 2)[0]);
    }
}
