using System.Text.Json.Serialization;

namespace REBOOT.Application.Coach;

public sealed record CoachStatusResponse(string Provider, bool IsConfigured, bool ConsentGranted, DateTimeOffset? ConsentUpdatedAt, string? ConsentPolicyVersion);
public sealed record CoachConsentResponse(bool IsGranted, DateTimeOffset? UpdatedAt, string? PolicyVersion);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CoachConsentRequest(bool? IsGranted);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CoachChatRequest(string? Message);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CoachProgressRequest(string? Period);

public sealed record CoachReplyResponse(string Message, string Source, string? DataPeriod, bool ContextSharedWithProvider);

public sealed record CoachConsentRecord(bool IsGranted, DateTimeOffset? UpdatedAt, string? PolicyVersion);

public interface ICoachConsentRepository
{
    Task<CoachConsentRecord?> GetAsync(Guid userId, CancellationToken cancellationToken);
    Task<CoachConsentRecord?> SetAsync(Guid userId, bool isGranted, DateTimeOffset updatedAt, string policyVersion, CancellationToken cancellationToken);
}

[Flags]
public enum CoachContextScope
{
    None = 0,
    Sleep = 1,
    Activity = 2,
    Nutrition = 4,
    DigitalWellbeing = 8,
    Habits = 16,
    Challenge = 32,
    Progress = 64,
    DailySuggestions = Sleep | Activity | Nutrition | DigitalWellbeing | Habits | Challenge | Progress
}

public sealed record CoachAssessmentContext(
    decimal? AverageSleepHours,
    string? BedtimeConsistency,
    string? DailyMovement,
    string? ExerciseExperience,
    string? MealRegularity,
    string? FruitVegetableFrequency,
    int? WaterCupsPerDay,
    decimal? RecreationalScreenHours,
    string? SelfReportedStress,
    string? RelaxationFrequency);

public sealed record CoachChallengeContext(
    int CurrentDay,
    int TotalDays,
    int CompletedDays,
    int CompletedTasks,
    int TotalTasks,
    int CompletionPercentage,
    string Phase,
    string Status,
    int TodayCompletedTasks,
    int TodayTotalTasks,
    IReadOnlyList<string> TodayTasks);
public sealed record CoachHabitContext(string Title, int Entries, int Completed);
public sealed record CoachProgressContext(
    int RangeDays,
    int? TrackingDays,
    int? DaysWithoutTracking,
    int? SleepRecordedDays,
    double? AverageSleepMinutes,
    int? ActivityDays,
    int? TotalActivityMinutes,
    int? NutritionRecordedDays,
    int? FruitVegetableRecordedDays,
    int? HydrationRecordedDays,
    int? ScreenRecordedDays,
    double? AverageRecreationalScreenMinutes,
    int? HabitEntries,
    int? CompletedHabitEntries,
    double? HabitCompletionPercent,
    IReadOnlyList<CoachHabitContext> Habits);

public sealed record CoachContext(
    string DateRangeUtc,
    IReadOnlyList<string> SelectedGoals,
    CoachAssessmentContext? Assessment,
    CoachChallengeContext? Challenge,
    CoachProgressContext? Progress);

public interface ICoachContextPreparer
{
    Task<CoachContext> PrepareAsync(Guid userId, string period, CoachContextScope scope, CancellationToken cancellationToken);
}

public sealed record CoachProviderResult(bool IsSuccess, string? Message, string FailureCode)
{
    public static CoachProviderResult Success(string message) => new(true, message, string.Empty);
    public static CoachProviderResult Failure(string failureCode) => new(false, null, failureCode);
}

public interface ICoachProvider
{
    string ProviderName { get; }
    bool IsConfigured { get; }
    Task<CoachProviderResult> GenerateAsync(string instructions, string input, CancellationToken cancellationToken);
}

public static class CoachMessageValidator
{
    public const int MaximumMessageLength = 2000;

    public static string? Validate(string? message) => string.IsNullOrWhiteSpace(message)
        ? "Enter a question for the coach."
        : message.Trim().Length > MaximumMessageLength
            ? $"Messages must be {MaximumMessageLength} characters or fewer."
            : null;
}
