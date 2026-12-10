using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using REBOOT.Application.Challenges;
using REBOOT.Domain.Assessments;
using REBOOT.Domain.Challenges;

namespace REBOOT.Tests;

public sealed class ChallengeEngineTests(InMemoryApiFactory factory) : IClassFixture<InMemoryApiFactory>
{
    [Fact]
    public async Task User_can_start_challenge_and_complete_then_undo_a_task()
    {
        var ct = TestContext.Current.CancellationToken;
        using var client = factory.CreateSecureClient();
        await RegisterAsync(client, ct);
        using var noAssessment = await client.PostAsync("/api/challenges/start", null, ct);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noAssessment.StatusCode);
        using var assessment = await client.PostAsJsonAsync("/api/assessments", ValidAssessment(), ct);
        Assert.Equal(HttpStatusCode.Created, assessment.StatusCode);

        using var started = await client.PostAsync("/api/challenges/start", null, ct);
        Assert.Equal(HttpStatusCode.Created, started.StatusCode);
        var body = await started.Content.ReadFromJsonAsync<ChallengeResponse>(ct);
        Assert.NotNull(body);
        Assert.Equal(30, body.Progress.TotalDays);
        Assert.Equal(60, body.Progress.TotalTasks);
        Assert.Equal(body.StartDate.AddDays(29), body.EndDate);
        Assert.Equal(30, body.Days.Count);
        Assert.Equal("Awareness", body.Days[0].Phase);
        Assert.Equal("Reset", body.Days[7].Phase);
        Assert.Equal("Strengthen", body.Days[14].Phase);
        Assert.Equal("Sustain", body.Days[21].Phase);
        Assert.All(body.Days, day => Assert.Equal(day.Date, body.StartDate.AddDays(day.DayNumber - 1)));

        using var duplicate = await client.PostAsync("/api/challenges/start", null, ct);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var current = await client.GetAsync("/api/challenges/current", ct);
        using var today = await client.GetAsync("/api/challenges/current/today", ct);
        using var history = await client.GetAsync("/api/challenges/history", ct);
        Assert.Equal(HttpStatusCode.OK, current.StatusCode);
        Assert.Equal(HttpStatusCode.OK, today.StatusCode);
        Assert.Equal(HttpStatusCode.OK, history.StatusCode);
        var task = body.Days[0].Tasks[0];
        using var future = await client.PatchAsJsonAsync($"/api/challenges/tasks/{body.Days[1].Tasks[0].Id}/completion", new { isCompleted = true }, ct);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, future.StatusCode);
        using var completed = await client.PatchAsJsonAsync($"/api/challenges/tasks/{task.Id}/completion", new { isCompleted = true }, ct);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        var afterFirstComplete = await completed.Content.ReadFromJsonAsync<ChallengeResponse>(ct);
        Assert.Equal(1, afterFirstComplete!.Progress.CompletedTasks);
        Assert.Equal(2, afterFirstComplete.Progress.CompletionPercentage);
        using var completeDay = await client.PatchAsJsonAsync($"/api/challenges/tasks/{body.Days[0].Tasks[1].Id}/completion", new { isCompleted = true }, ct);
        var afterComplete = await completeDay.Content.ReadFromJsonAsync<ChallengeResponse>(ct);
        Assert.Equal(1, afterComplete!.Progress.CompletedDays);
        using var undoDay = await client.PatchAsJsonAsync($"/api/challenges/tasks/{body.Days[0].Tasks[1].Id}/completion", new { isCompleted = false }, ct);
        var afterUndoDay = await undoDay.Content.ReadFromJsonAsync<ChallengeResponse>(ct);
        Assert.Equal(0, afterUndoDay!.Progress.CompletedDays);

        using var undone = await client.PatchAsJsonAsync($"/api/challenges/tasks/{task.Id}/completion", new { isCompleted = false }, ct);
        Assert.Equal(HttpStatusCode.OK, undone.StatusCode);
        var afterUndo = await undone.Content.ReadFromJsonAsync<ChallengeResponse>(ct);
        Assert.Equal(0, afterUndo!.Progress.CompletedTasks);
        using var missingValue = await client.PatchAsJsonAsync($"/api/challenges/tasks/{task.Id}/completion", new { }, ct);
        Assert.Equal(HttpStatusCode.BadRequest, missingValue.StatusCode);
    }

    [Fact]
    public async Task Anonymous_cannot_start_and_other_user_cannot_read_challenge()
    {
        var ct = TestContext.Current.CancellationToken;
        using var anonymous = factory.CreateSecureClient();
        using var rejected = await anonymous.GetAsync("/api/challenges/current", ct);
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);

        using var first = factory.CreateSecureClient();
        using var second = factory.CreateSecureClient();
        await RegisterAsync(first, ct);
        using var assessment = await first.PostAsJsonAsync("/api/assessments", ValidAssessment(), ct);
        using var started = await first.PostAsync("/api/challenges/start", null, ct);
        var challenge = await started.Content.ReadFromJsonAsync<ChallengeResponse>(ct);
        await RegisterAsync(second, ct);
        using var hidden = await second.GetAsync("/api/challenges/current", ct);
        using var foreignTask = await second.PatchAsJsonAsync($"/api/challenges/tasks/{challenge!.Days[0].Tasks[0].Id}/completion", new { isCompleted = true }, ct);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignTask.StatusCode);
    }

    [Fact]
    public void Generator_creates_exact_dates_phases_and_assessment_goal_tasks()
    {
        var generator = new ChallengeTaskGenerator();
        var first = LifestyleAssessment.Create(Guid.NewGuid(), Answers("improve_sleep", "increase_activity"), DateTimeOffset.UtcNow);
        var challenge = generator.Generate(first.UserId, first, new DateOnly(2026, 12, 1), DateTimeOffset.UtcNow);
        var alternate = LifestyleAssessment.Create(Guid.NewGuid(), Answers("build_daily_routines"), DateTimeOffset.UtcNow);
        alternate.Update(Answers("build_daily_routines") with
        {
            BedtimeConsistency = "mostly_consistent", BedtimeScreenUse = "never", PhoneBeforeSleep = "never"
        }, DateTimeOffset.UtcNow);
        var alternateChallenge = generator.Generate(alternate.UserId, alternate, new DateOnly(2026, 12, 1), DateTimeOffset.UtcNow);
        Assert.Equal(30, challenge.Days.Count);
        Assert.Equal(ChallengePhase.Awareness, challenge.Days[0].Phase);
        Assert.Equal(ChallengePhase.Reset, challenge.Days[7].Phase);
        Assert.Equal(ChallengePhase.Strengthen, challenge.Days[14].Phase);
        Assert.Equal(ChallengePhase.Sustain, challenge.Days[21].Phase);
        Assert.All(challenge.Days, day =>
        {
            Assert.Equal(2, day.Tasks.Count);
            Assert.All(day.Tasks, task => Assert.Equal(day.Id, task.ChallengeDayId));
        });
        Assert.Contains(challenge.Days.SelectMany(day => day.Tasks), task => task.Title == "Support your sleep goal");
        Assert.Contains(challenge.Days.SelectMany(day => day.Tasks), task => task.Title == "Support your movement goal");
        Assert.NotEqual(challenge.Days[0].Tasks[0].Title, alternateChallenge.Days[0].Tasks[0].Title);
        Assert.Equal(new DateOnly(2026, 12, 30), challenge.EndDate);
    }

    [Fact]
    public void Challenge_completes_only_after_end_date_and_cannot_be_reopened()
    {
        var generator = new ChallengeTaskGenerator();
        var assessment = LifestyleAssessment.Create(Guid.NewGuid(), Answers("build_daily_routines"), DateTimeOffset.UtcNow);
        var challenge = generator.Generate(assessment.UserId, assessment, new DateOnly(2026, 12, 1), DateTimeOffset.UtcNow);
        var now = DateTimeOffset.UtcNow;
        var tasks = challenge.Days.SelectMany(day => day.Tasks).ToArray();
        foreach (var task in tasks.Take(tasks.Length - 1))
            Assert.Equal(ChallengeTaskUpdateResult.Updated, challenge.SetTaskCompletion(task.Id, true, challenge.EndDate, now));
        Assert.Equal(ChallengeStatus.Active, challenge.Status);
        Assert.Equal(ChallengeTaskUpdateResult.Updated, challenge.SetTaskCompletion(tasks[^1].Id, true, challenge.EndDate, now));

        Assert.Equal(ChallengeStatus.Completed, challenge.Status);
        Assert.NotNull(challenge.CompletedAt);
        Assert.Equal(ChallengeTaskUpdateResult.ChallengeCompleted,
            challenge.SetTaskCompletion(challenge.Days[0].Tasks[0].Id, false, challenge.EndDate, now));
    }

    private static object ValidAssessment() => new
    {
        averageSleepHours = 7.5m, bedtimeConsistency = "varies", sleepQuality = "good", bedtimeScreenUse = "often",
        activityDaysPerWeek = 1, activityMinutesPerSession = 20, dailyMovement = "some_movement", exerciseExperience = "new",
        mealRegularity = "sometimes_irregular", fruitVegetableFrequency = "less_than_daily", waterCupsPerDay = 4,
        foodHabitChallenge = "planning", recreationalScreenHours = 5m, socialMediaFrequency = "daily", phoneBeforeSleep = "often",
        screenControlDifficulty = "somewhat", selfReportedStress = "high", relaxationFrequency = "never",
        perceivedStressManagement = "difficult", goals = new[] { "improve_sleep", "increase_activity", "manage_stress" }
    };

    private static LifestyleAssessmentAnswers Answers(params string[] goals) => new(
        6m, "varies", "fair", "often", 1, 20, "mostly_sitting", "new", "often_irregular", "less_than_daily", 4,
        "planning", 5m, "daily", "often", "somewhat", "high", "never", "difficult", goals);

    private static async Task RegisterAsync(HttpClient client, CancellationToken ct)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Challenge Test User", email = $"{Guid.NewGuid():N}@example.test", password = "Secure challenge passphrase 42!"
        }, ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        client.DefaultRequestHeaders.Add("Cookie", cookie.Split(';', 2)[0]);
    }
}
