using REBOOT.Application.Challenges;
using REBOOT.Domain.Challenges;
using REBOOT.Domain.Tracking;

namespace REBOOT.Application.Analytics;

public sealed class AnalyticsService(
    IAnalyticsRepository repository,
    ChallengeService challenges,
    TimeProvider timeProvider)
{
    public async Task<DashboardSummaryResponse> GetDashboardAsync(Guid userId, CancellationToken cancellationToken)
    {
        var today = UtcToday();
        var challenge = await challenges.GetCurrentAsync(userId, cancellationToken);
        var snapshot = await repository.GetAsync(userId, today.AddDays(-6), today, cancellationToken);
        var week = BuildOverview("7d", today.AddDays(-6), today, snapshot, challenge);
        var todayTasks = challenge?.Days.SingleOrDefault(day => day.Date == today)?.Tasks ?? [];
        var challengeCard = challenge is null ? null : new DashboardChallenge(
            challenge.Status,
            challenge.CurrentDayNumber,
            challenge.Progress.TotalDays,
            challenge.CurrentPhase,
            challenge.Progress.CompletedTasks,
            challenge.Progress.TotalTasks,
            challenge.Progress.CompletionPercentage,
            challenge.Progress.CompletedDays,
            Math.Max(0, challenge.Progress.TotalDays - challenge.CurrentDayNumber),
            todayTasks);
        var completedTasks = challenge?.Days.SelectMany(day => day.Tasks
                .Where(task => task.IsCompleted && task.CompletedAt.HasValue)
                .Select(task => (CompletedAt: task.CompletedAt!.Value, task.Title, day.Phase)))
            .OrderByDescending(task => task.CompletedAt).Take(5)
            .Select(task => new DashboardRecentTask(DateOnly.FromDateTime(task.CompletedAt.UtcDateTime), task.Title, task.Phase)).ToArray() ?? [];
        var recordById = snapshot.Tracking.ToDictionary(record => record.Id);
        var completedHabits = snapshot.Habits.Where(habit => habit.IsCompleted && recordById.ContainsKey(habit.TrackingId))
            .OrderByDescending(habit => habit.CompletedAt).Take(5)
            .Select(habit => new DashboardRecentHabit(recordById[habit.TrackingId].Date,
                DailyHabitCatalog.All.FirstOrDefault(item => item.Code == habit.Code).Title ?? habit.Code)).ToArray();
        var recentTracking = week.Days.Where(day => day.HasTrackingRecord).OrderByDescending(day => day.Date).Take(5)
            .Select(day => new DashboardRecentTracking(day.Date, day.SleepMinutes, day.ActivityMinutes,
                day.RecreationalScreenMinutes, day.HabitEntries, day.CompletedHabits)).ToArray();

        return new DashboardSummaryResponse(today, snapshot.HasAssessment, challengeCard, week.Metrics,
            week.Days, recentTracking, completedTasks, completedHabits);
    }

    public async Task<AnalyticsOverviewResponse?> GetOverviewAsync(
        Guid userId, string? periodValue, CancellationToken cancellationToken)
    {
        if (!TryParsePeriod(periodValue, out var period)) return null;
        var today = UtcToday();
        var challenge = await challenges.GetCurrentAsync(userId, cancellationToken);
        var (start, end) = period switch
        {
            AnalyticsPeriod.SevenDays => (today.AddDays(-6), today),
            AnalyticsPeriod.ThirtyDays => (today.AddDays(-29), today),
            AnalyticsPeriod.Challenge when challenge is not null => (challenge.StartDate, challenge.EndDate),
            _ => (today.AddDays(-29), today)
        };
        var snapshot = await repository.GetAsync(userId, start, end, cancellationToken);
        var label = period switch { AnalyticsPeriod.SevenDays => "7d", AnalyticsPeriod.ThirtyDays => "30d", _ => "challenge" };
        return BuildOverview(label, start, end, snapshot, challenge);
    }

    public static bool TryParsePeriod(string? value, out AnalyticsPeriod period)
    {
        period = value?.Trim().ToLowerInvariant() switch
        {
            "7d" => AnalyticsPeriod.SevenDays,
            "30d" => AnalyticsPeriod.ThirtyDays,
            "challenge" => AnalyticsPeriod.Challenge,
            _ => (AnalyticsPeriod)(-1)
        };
        return Enum.IsDefined(period);
    }

    private AnalyticsOverviewResponse BuildOverview(
        string label, DateOnly start, DateOnly end, AnalyticsDataSnapshot snapshot, ChallengeResponse? challenge)
    {
        var tracking = snapshot.Tracking.ToDictionary(record => record.Date);
        var activityByTracking = snapshot.Activities.GroupBy(entry => entry.TrackingId)
            .ToDictionary(group => group.Key, group => group.ToArray());
        var habitsByTracking = snapshot.Habits.GroupBy(entry => entry.TrackingId)
            .ToDictionary(group => group.Key, group => group.ToArray());
        var challengeByDate = challenge?.Days.Where(day => day.Date >= start && day.Date <= end)
            .ToDictionary(day => day.Date, day => day.Tasks) ?? [];
        var days = new List<AnalyticsDayPoint>();
        for (var date = start; date <= end; date = date.AddDays(1))
        {
            tracking.TryGetValue(date, out var record);
            var activities = record is not null && activityByTracking.TryGetValue(record.Id, out var foundActivities) ? foundActivities : [];
            var habits = record is not null && habitsByTracking.TryGetValue(record.Id, out var foundHabits) ? foundHabits : [];
            var tasks = challengeByDate.TryGetValue(date, out var foundTasks) ? foundTasks : null;
            var nutritionRecorded = record is not null && (record.MealsRecorded.HasValue ||
                record.FruitVegetablesIncluded.HasValue || record.WaterCupsEstimate.HasValue);
            days.Add(new AnalyticsDayPoint(date, record is not null, record?.SleepMinutes,
                activities.Length == 0 ? null : activities.Sum(item => item.Minutes), record?.ScreenMinutes,
                record?.ScreenFreeBeforeBed, nutritionRecorded, record?.MealsRecorded,
                record?.FruitVegetablesIncluded, record?.WaterCupsEstimate, habits.Length,
                habits.Count(item => item.IsCompleted), tasks?.Count, tasks?.Count(item => item.IsCompleted)));
        }

        var recordedSleep = days.Where(day => day.SleepMinutes.HasValue).ToArray();
        var screenRecorded = days.Where(day => day.RecreationalScreenMinutes.HasValue).ToArray();
        var activityDays = days.Where(day => day.ActivityMinutes.HasValue).ToArray();
        var nutritionDays = days.Where(day => day.NutritionRecorded).ToArray();
        var fruitDays = days.Where(day => day.FruitVegetablesIncluded.HasValue).ToArray();
        var waterDays = days.Where(day => day.WaterCupsEstimate.HasValue).ToArray();
        var habitEntries = snapshot.Habits;
        var metrics = new AnalyticsMetrics(
            snapshot.Tracking.Count,
            Math.Max(0, days.Count - snapshot.Tracking.Count),
            recordedSleep.Length == 0 ? null : recordedSleep.Average(day => day.SleepMinutes!.Value),
            recordedSleep.Length,
            activityDays.Sum(day => day.ActivityMinutes!.Value),
            activityDays.Length,
            activityDays.Length == 0 ? null : activityDays.Average(day => day.ActivityMinutes!.Value),
            nutritionDays.Length,
            nutritionDays.Length == 0 ? null : nutritionDays.Length * 100d / days.Count,
            fruitDays.Length,
            fruitDays.Count(day => day.FruitVegetablesIncluded == true),
            waterDays.Length,
            screenRecorded.Length == 0 ? null : screenRecorded.Average(day => day.RecreationalScreenMinutes!.Value),
            screenRecorded.Length,
            days.Count(day => day.ScreenFreeBeforeBed.HasValue),
            days.Count(day => day.ScreenFreeBeforeBed == true),
            habitEntries.Count,
            habitEntries.Count(entry => entry.IsCompleted),
            habitEntries.Count == 0 ? null : habitEntries.Count(entry => entry.IsCompleted) * 100d / habitEntries.Count);
        var breakdown = snapshot.Activities.GroupBy(entry => entry.Type).Select(group => new AnalyticsActivityPoint(group.Key, group.Sum(entry => entry.Minutes)))
            .OrderByDescending(item => item.Minutes).ToArray();
        var habitsBreakdown = DailyHabitCatalog.All.Select(option =>
            {
                var entries = habitEntries.Where(entry => entry.Code == option.Code).ToArray();
                return new AnalyticsHabitPoint(option.Code, option.Title, entries.Length, entries.Count(entry => entry.IsCompleted));
            }).OrderByDescending(item => item.Entries == 0 ? 0 : (double)item.Completed / item.Entries).ToArray();
        return new AnalyticsOverviewResponse(label, start, end, metrics, days, breakdown, habitsBreakdown,
            CreateInsights(label, metrics));
    }

    private static IReadOnlyList<string> CreateInsights(string period, AnalyticsMetrics metrics)
    {
        var insights = new List<string>();
        var requestedDays = period == "7d" ? 7 : period == "30d" ? 30 : 30;
        if (metrics.SleepRecordedDays > 0)
        {
            var qualifier = metrics.SleepRecordedDays == requestedDays ? "every day" : $"{metrics.SleepRecordedDays} of {requestedDays} days";
            insights.Add($"You recorded sleep on {qualifier} in this {PeriodLabel(period)}.");
            insights.Add($"Your average recorded sleep duration was {metrics.AverageSleepMinutes!.Value / 60d:0.0} hours in this {PeriodLabel(period)}.");
        }
        else insights.Add($"No sleep duration was recorded in this {PeriodLabel(period)}.");
        if (metrics.HabitEntries > 0)
            insights.Add($"You completed {metrics.CompletedHabitEntries} of {metrics.HabitEntries} recorded habit entries in this {PeriodLabel(period)}.");
        else insights.Add($"No habit entries were recorded in this {PeriodLabel(period)}.");
        return insights;
    }

    private static string PeriodLabel(string period) => period switch
    {
        "7d" => "last 7 days", "30d" => "last 30 days", _ => "challenge period"
    };

    private DateOnly UtcToday() => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
}
