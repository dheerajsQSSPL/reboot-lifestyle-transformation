using REBOOT.Domain.Tracking;

namespace REBOOT.Application.Tracking;

public static class TrackingValidator
{
    private static readonly HashSet<string> ClearableFields = new(StringComparer.Ordinal)
    {
        "sleepDurationMinutes", "sleepQuality", "mealsRecorded", "fruitVegetablesIncluded", "waterCupsEstimate",
        "recreationalScreenTimeMinutes", "socialMediaTimeMinutes", "screenFreeBeforeBed"
    };
    private static readonly HashSet<string> ActivityTypes = new(StringComparer.Ordinal)
    { "walking", "running", "cycling", "strength_training", "yoga", "other" };
    private static readonly HashSet<string> Intensities = new(StringComparer.Ordinal) { "light", "moderate", "vigorous" };
    private static readonly HashSet<string> SleepQualities = new(StringComparer.Ordinal)
    { "very_poor", "poor", "fair", "good", "very_good" };

    public static IReadOnlyDictionary<string, string[]> ValidatePatch(DailyTrackingPatchRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (request.SleepDurationMinutes is < 0 or > 1440) Add(errors, nameof(request.SleepDurationMinutes), "Enter a duration from 0 to 1440 minutes.");
        if (request.SleepQuality is not null && !SleepQualities.Contains(request.SleepQuality)) Add(errors, nameof(request.SleepQuality), "Choose one of the listed sleep quality options.");
        if (request.MealsRecorded is < 0 or > 12) Add(errors, nameof(request.MealsRecorded), "Enter a meal count from 0 to 12.");
        if (request.WaterCupsEstimate is < 0 or > 24) Add(errors, nameof(request.WaterCupsEstimate), "Enter an estimate from 0 to 24 cups.");
        if (request.RecreationalScreenTimeMinutes is < 0 or > 1080) Add(errors, nameof(request.RecreationalScreenTimeMinutes), "Enter estimated recreational screen time from 0 to 1080 minutes.");
        if (request.SocialMediaTimeMinutes is < 0 or > 1080) Add(errors, nameof(request.SocialMediaTimeMinutes), "Enter social media time from 0 to 1080 minutes.");
        var clears = request.ClearFields ?? [];
        if (clears.Any(field => !ClearableFields.Contains(field)) || clears.Distinct(StringComparer.Ordinal).Count() != clears.Count)
            Add(errors, nameof(request.ClearFields), "Clear fields must be unique supported field names.");
        if (request.SleepDurationMinutes.HasValue && clears.Contains("sleepDurationMinutes") ||
            request.SleepQuality is not null && clears.Contains("sleepQuality") ||
            request.MealsRecorded.HasValue && clears.Contains("mealsRecorded") ||
            request.FruitVegetablesIncluded.HasValue && clears.Contains("fruitVegetablesIncluded") ||
            request.WaterCupsEstimate.HasValue && clears.Contains("waterCupsEstimate") ||
            request.RecreationalScreenTimeMinutes.HasValue && clears.Contains("recreationalScreenTimeMinutes") ||
            request.SocialMediaTimeMinutes.HasValue && clears.Contains("socialMediaTimeMinutes") ||
            request.ScreenFreeBeforeBed.HasValue && clears.Contains("screenFreeBeforeBed"))
            Add(errors, nameof(request.ClearFields), "A field cannot be supplied and cleared in the same request.");
        if (request.SleepDurationMinutes is null && request.SleepQuality is null && request.MealsRecorded is null &&
            request.FruitVegetablesIncluded is null && request.WaterCupsEstimate is null &&
            request.RecreationalScreenTimeMinutes is null && request.SocialMediaTimeMinutes is null &&
            request.ScreenFreeBeforeBed is null && clears.Count == 0)
            Add(errors, "request", "Provide at least one tracking field or clearFields value.");
        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> ValidateActivity(ActivityRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (request.ActivityType is null || !ActivityTypes.Contains(request.ActivityType)) Add(errors, nameof(request.ActivityType), "Choose a supported activity type.");
        if (request.DurationMinutes is null or < 1 or > 600) Add(errors, nameof(request.DurationMinutes), "Enter a duration from 1 to 600 minutes.");
        if (request.Intensity is not null && !Intensities.Contains(request.Intensity)) Add(errors, nameof(request.Intensity), "Choose light, moderate, or vigorous intensity.");
        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> ValidateHabit(string habitCode, HabitCompletionRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (!DailyHabitCatalog.IsSupported(habitCode)) Add(errors, "habitCode", "Choose a supported REBOOT habit.");
        if (request.IsCompleted is null) Add(errors, nameof(request.IsCompleted), "Specify whether the habit is completed.");
        return errors;
    }

    private static void Add(IDictionary<string, string[]> errors, string field, string message) => errors[field] = [message];
}
