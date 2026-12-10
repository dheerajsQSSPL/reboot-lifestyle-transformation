using System.Text.Json.Serialization;
using REBOOT.Domain.Tracking;

namespace REBOOT.Application.Tracking;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DailyTrackingPatchRequest
{
    public int? SleepDurationMinutes { get; init; }
    public string? SleepQuality { get; init; }
    public int? MealsRecorded { get; init; }
    public bool? FruitVegetablesIncluded { get; init; }
    public int? WaterCupsEstimate { get; init; }
    public int? RecreationalScreenTimeMinutes { get; init; }
    public int? SocialMediaTimeMinutes { get; init; }
    public bool? ScreenFreeBeforeBed { get; init; }
    public IReadOnlyCollection<string>? ClearFields { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ActivityRequest(string? ActivityType, int? DurationMinutes, string? Intensity);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record HabitCompletionRequest(bool? IsCompleted);

public sealed record ActivityEntryResponse(Guid Id, string ActivityType, int DurationMinutes, string? Intensity, DateTimeOffset CreatedAt);
public sealed record DailyHabitResponse(string Code, string Title, bool IsCompleted, DateTimeOffset? CompletedAt);
public sealed record DailyCategoryStatus(bool Sleep, bool PhysicalActivity, bool Nutrition, bool DigitalWellbeing, bool Habits);
public sealed record DailyTrackingResponse(
    Guid Id,
    DateOnly TrackingDate,
    int? SleepDurationMinutes,
    string? SleepQuality,
    int? MealsRecorded,
    bool? FruitVegetablesIncluded,
    int? WaterCupsEstimate,
    int? RecreationalScreenTimeMinutes,
    int? SocialMediaTimeMinutes,
    bool? ScreenFreeBeforeBed,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ActivityEntryResponse> Activities,
    IReadOnlyList<DailyHabitResponse> Habits,
    DailyCategoryStatus Categories)
{
    public static DailyTrackingResponse From(DailyTracking tracking)
    {
        var activities = tracking.Activities.OrderBy(activity => activity.CreatedAt).Select(activity =>
            new ActivityEntryResponse(activity.Id, ActivityCode(activity.ActivityType), activity.DurationMinutes,
                activity.Intensity?.ToString().ToLowerInvariant(), activity.CreatedAt)).ToArray();
        var habitLabels = DailyHabitCatalog.All.ToDictionary(habit => habit.Code, habit => habit.Title, StringComparer.Ordinal);
        var habits = tracking.Habits.OrderBy(habit => habit.HabitCode).Select(habit =>
            new DailyHabitResponse(habit.HabitCode, habitLabels[habit.HabitCode], habit.IsCompleted, habit.CompletedAt)).ToArray();
        return new DailyTrackingResponse(tracking.Id, tracking.TrackingDate, tracking.SleepDurationMinutes,
            SleepQualityCode(tracking.SleepQuality), tracking.MealsRecorded, tracking.FruitVegetablesIncluded, tracking.WaterCupsEstimate,
            tracking.RecreationalScreenTimeMinutes, tracking.SocialMediaTimeMinutes, tracking.ScreenFreeBeforeBed,
            tracking.CreatedAt, tracking.UpdatedAt, activities, habits,
            new DailyCategoryStatus(tracking.SleepDurationMinutes.HasValue || tracking.SleepQuality.HasValue,
                activities.Length > 0, tracking.MealsRecorded.HasValue || tracking.FruitVegetablesIncluded.HasValue || tracking.WaterCupsEstimate.HasValue,
                tracking.RecreationalScreenTimeMinutes.HasValue || tracking.SocialMediaTimeMinutes.HasValue || tracking.ScreenFreeBeforeBed.HasValue,
                habits.Length > 0));
    }

    private static string ActivityCode(ActivityType activityType) => activityType switch
    {
        ActivityType.Walking => "walking",
        ActivityType.Running => "running",
        ActivityType.Cycling => "cycling",
        ActivityType.StrengthTraining => "strength_training",
        ActivityType.Yoga => "yoga",
        _ => "other"
    };

    private static string? SleepQualityCode(SleepQuality? quality) => quality switch
    {
        REBOOT.Domain.Tracking.SleepQuality.VeryPoor => "very_poor",
        REBOOT.Domain.Tracking.SleepQuality.Poor => "poor",
        REBOOT.Domain.Tracking.SleepQuality.Fair => "fair",
        REBOOT.Domain.Tracking.SleepQuality.Good => "good",
        REBOOT.Domain.Tracking.SleepQuality.VeryGood => "very_good",
        _ => null
    };
}

public sealed record TrackingTodayResponse(DateOnly TrackingDate, DailyTrackingResponse? Tracking);
public sealed record TrackingHistoryResponse(IReadOnlyList<DailyTrackingResponse> Records, int Page, int PageSize, bool HasMore);
public sealed record TrackingHabitOption(string Code, string Title);

public interface IDailyTrackingRepository
{
    Task<DailyTracking?> FindByDateAsync(Guid userId, DateOnly date, CancellationToken cancellationToken);
    Task<DailyTracking> GetOrCreateAsync(Guid userId, DateOnly date, DateTimeOffset now, CancellationToken cancellationToken);
    Task<IReadOnlyList<DailyTracking>> FindHistoryAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken);
    void AddActivity(ActivityEntry activity);
    void AddHabit(DailyHabitEntry habit);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
