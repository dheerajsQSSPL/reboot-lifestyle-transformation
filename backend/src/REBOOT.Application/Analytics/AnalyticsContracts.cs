using REBOOT.Application.Challenges;
using REBOOT.Domain.Tracking;

namespace REBOOT.Application.Analytics;

public sealed record AnalyticsActivityPoint(string ActivityType, int Minutes);
public sealed record AnalyticsHabitPoint(string Code, string Title, int Entries, int Completed);
public sealed record AnalyticsDayPoint(
    DateOnly Date,
    bool HasTrackingRecord,
    int? SleepMinutes,
    int? ActivityMinutes,
    int? RecreationalScreenMinutes,
    bool? ScreenFreeBeforeBed,
    bool NutritionRecorded,
    int? MealsRecorded,
    bool? FruitVegetablesIncluded,
    int? WaterCupsEstimate,
    int HabitEntries,
    int CompletedHabits,
    int? ChallengeTasks,
    int? CompletedChallengeTasks);
public sealed record AnalyticsMetrics(
    int TrackingDays,
    int DaysWithoutTracking,
    double? AverageSleepMinutes,
    int SleepRecordedDays,
    int TotalActivityMinutes,
    int ActivityDays,
    double? AverageActivityMinutes,
    int NutritionDays,
    double? NutritionConsistencyPercent,
    int FruitVegetableRecordedDays,
    int FruitVegetableDays,
    int HydrationRecordedDays,
    double? AverageRecreationalScreenMinutes,
    int ScreenRecordedDays,
    int ScreenFreeBeforeBedRecordedDays,
    int ScreenFreeBeforeBedDays,
    int HabitEntries,
    int CompletedHabitEntries,
    double? HabitCompletionPercent);
public sealed record DashboardRecentTracking(DateOnly Date, int? SleepMinutes, int? ActivityMinutes, int? ScreenMinutes, int HabitEntries, int CompletedHabits);
public sealed record DashboardRecentTask(DateOnly Date, string Title, string Phase);
public sealed record DashboardRecentHabit(DateOnly Date, string Title);
public sealed record DashboardChallenge(
    string Status,
    int CurrentDay,
    int TotalDays,
    string CurrentPhase,
    int CompletedTasks,
    int TotalTasks,
    int CompletionPercent,
    int CompletedDays,
    int UpcomingDays,
    IReadOnlyList<ChallengeTaskResponse> TodayTasks);
public sealed record DashboardSummaryResponse(
    DateOnly UtcDate,
    bool HasAssessment,
    DashboardChallenge? Challenge,
    AnalyticsMetrics Lifestyle,
    IReadOnlyList<AnalyticsDayPoint> Week,
    IReadOnlyList<DashboardRecentTracking> RecentTracking,
    IReadOnlyList<DashboardRecentTask> RecentCompletedTasks,
    IReadOnlyList<DashboardRecentHabit> RecentCompletedHabits);
public sealed record AnalyticsOverviewResponse(
    string Period,
    DateOnly StartDate,
    DateOnly EndDate,
    AnalyticsMetrics Metrics,
    IReadOnlyList<AnalyticsDayPoint> Days,
    IReadOnlyList<AnalyticsActivityPoint> ActivityBreakdown,
    IReadOnlyList<AnalyticsHabitPoint> HabitBreakdown,
    IReadOnlyList<string> Insights);

public sealed record AnalyticsActivityRecord(Guid TrackingId, string Type, int Minutes);
public sealed record AnalyticsHabitRecord(Guid TrackingId, string Code, bool IsCompleted, DateTimeOffset? CompletedAt);
public sealed record AnalyticsTrackingRecord(
    Guid Id,
    DateOnly Date,
    int? SleepMinutes,
    int? MealsRecorded,
    bool? FruitVegetablesIncluded,
    int? WaterCupsEstimate,
    int? ScreenMinutes,
    bool? ScreenFreeBeforeBed);
public sealed record AnalyticsDataSnapshot(
    IReadOnlyList<AnalyticsTrackingRecord> Tracking,
    IReadOnlyList<AnalyticsActivityRecord> Activities,
    IReadOnlyList<AnalyticsHabitRecord> Habits,
    bool HasAssessment);

public interface IAnalyticsRepository
{
    Task<AnalyticsDataSnapshot> GetAsync(Guid userId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);
}

public enum AnalyticsPeriod { SevenDays, ThirtyDays, Challenge }
