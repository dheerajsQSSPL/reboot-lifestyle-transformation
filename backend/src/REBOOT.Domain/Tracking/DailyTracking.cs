namespace REBOOT.Domain.Tracking;

public sealed class DailyTracking
{
    private static readonly HashSet<string> ClearableFields = new(StringComparer.Ordinal)
    {
        "sleepDurationMinutes", "sleepQuality", "mealsRecorded", "fruitVegetablesIncluded", "waterCupsEstimate",
        "recreationalScreenTimeMinutes", "socialMediaTimeMinutes", "screenFreeBeforeBed"
    };

    private DailyTracking() { }

    private DailyTracking(Guid id, Guid userId, DateOnly trackingDate, DateTimeOffset now)
    {
        Id = id;
        UserId = userId;
        TrackingDate = trackingDate;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateOnly TrackingDate { get; private set; }
    public int? SleepDurationMinutes { get; private set; }
    public SleepQuality? SleepQuality { get; private set; }
    public int? MealsRecorded { get; private set; }
    public bool? FruitVegetablesIncluded { get; private set; }
    public int? WaterCupsEstimate { get; private set; }
    public int? RecreationalScreenTimeMinutes { get; private set; }
    public int? SocialMediaTimeMinutes { get; private set; }
    public bool? ScreenFreeBeforeBed { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public List<ActivityEntry> Activities { get; private set; } = [];
    public List<DailyHabitEntry> Habits { get; private set; } = [];

    public static DailyTracking Create(Guid id, Guid userId, DateOnly trackingDate, DateTimeOffset now) =>
        new(id, userId, trackingDate, now);

    public bool Update(
        int? sleepDurationMinutes,
        SleepQuality? sleepQuality,
        int? mealsRecorded,
        bool? fruitVegetablesIncluded,
        int? waterCupsEstimate,
        int? recreationalScreenTimeMinutes,
        int? socialMediaTimeMinutes,
        bool? screenFreeBeforeBed,
        IReadOnlyCollection<string> clearFields,
        DateTimeOffset now)
    {
        if (sleepDurationMinutes is < 0 or > 1440) throw new ArgumentOutOfRangeException(nameof(sleepDurationMinutes));
        if (sleepQuality is not null && !Enum.IsDefined(sleepQuality.Value)) throw new ArgumentOutOfRangeException(nameof(sleepQuality));
        if (mealsRecorded is < 0 or > 12) throw new ArgumentOutOfRangeException(nameof(mealsRecorded));
        if (waterCupsEstimate is < 0 or > 24) throw new ArgumentOutOfRangeException(nameof(waterCupsEstimate));
        if (recreationalScreenTimeMinutes is < 0 or > 1080) throw new ArgumentOutOfRangeException(nameof(recreationalScreenTimeMinutes));
        if (socialMediaTimeMinutes is < 0 or > 1080) throw new ArgumentOutOfRangeException(nameof(socialMediaTimeMinutes));
        if (clearFields.Any(field => !ClearableFields.Contains(field)) || clearFields.Distinct(StringComparer.Ordinal).Count() != clearFields.Count)
            throw new ArgumentException("A clear field is unsupported or duplicated.", nameof(clearFields));
        if (sleepDurationMinutes.HasValue && clearFields.Contains("sleepDurationMinutes") ||
            sleepQuality.HasValue && clearFields.Contains("sleepQuality") ||
            mealsRecorded.HasValue && clearFields.Contains("mealsRecorded") ||
            fruitVegetablesIncluded.HasValue && clearFields.Contains("fruitVegetablesIncluded") ||
            waterCupsEstimate.HasValue && clearFields.Contains("waterCupsEstimate") ||
            recreationalScreenTimeMinutes.HasValue && clearFields.Contains("recreationalScreenTimeMinutes") ||
            socialMediaTimeMinutes.HasValue && clearFields.Contains("socialMediaTimeMinutes") ||
            screenFreeBeforeBed.HasValue && clearFields.Contains("screenFreeBeforeBed"))
            throw new ArgumentException("A field cannot be updated and cleared in the same request.", nameof(clearFields));

        var changed = false;
        changed |= SetIfProvided(sleepDurationMinutes, value => SleepDurationMinutes = value, "sleepDurationMinutes", clearFields);
        changed |= SetIfProvided(sleepQuality, value => SleepQuality = value, "sleepQuality", clearFields);
        changed |= SetIfProvided(mealsRecorded, value => MealsRecorded = value, "mealsRecorded", clearFields);
        changed |= SetIfProvided(fruitVegetablesIncluded, value => FruitVegetablesIncluded = value, "fruitVegetablesIncluded", clearFields);
        changed |= SetIfProvided(waterCupsEstimate, value => WaterCupsEstimate = value, "waterCupsEstimate", clearFields);
        changed |= SetIfProvided(recreationalScreenTimeMinutes, value => RecreationalScreenTimeMinutes = value, "recreationalScreenTimeMinutes", clearFields);
        changed |= SetIfProvided(socialMediaTimeMinutes, value => SocialMediaTimeMinutes = value, "socialMediaTimeMinutes", clearFields);
        changed |= SetIfProvided(screenFreeBeforeBed, value => ScreenFreeBeforeBed = value, "screenFreeBeforeBed", clearFields);
        if (changed) UpdatedAt = now;
        return changed;
    }

    public ActivityEntry AddActivity(ActivityType activityType, int durationMinutes, ActivityIntensity? intensity, DateTimeOffset now)
    {
        var activity = ActivityEntry.Create(Guid.NewGuid(), Id, activityType, durationMinutes, intensity, now);
        Activities.Add(activity);
        UpdatedAt = now;
        return activity;
    }

    public bool RemoveActivity(Guid activityId, DateTimeOffset now)
    {
        var activity = Activities.SingleOrDefault(entry => entry.Id == activityId);
        if (activity is null) return false;
        Activities.Remove(activity);
        UpdatedAt = now;
        return true;
    }

    public DailyHabitEntry SetHabitCompletion(string habitCode, bool isCompleted, DateTimeOffset now)
    {
        if (!DailyHabitCatalog.IsSupported(habitCode)) throw new ArgumentException("Unsupported habit code.", nameof(habitCode));
        var existing = Habits.SingleOrDefault(entry => entry.HabitCode == habitCode);
        if (existing is null)
        {
            var created = DailyHabitEntry.Create(Guid.NewGuid(), Id, habitCode, isCompleted, now);
            Habits.Add(created);
            UpdatedAt = now;
            return created;
        }
        if (existing.SetCompletion(isCompleted, now)) UpdatedAt = now;
        return existing;
    }

    private bool SetIfProvided<T>(T? value, Action<T?> set, string field, IReadOnlyCollection<string> clearFields) where T : struct
    {
        if (value.HasValue)
        {
            set(value);
            return true;
        }
        if (!clearFields.Contains(field)) return false;
        set(null);
        return true;
    }
}
