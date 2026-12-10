using REBOOT.Domain.Tracking;

namespace REBOOT.Application.Tracking;

public sealed class DailyTrackingService(IDailyTrackingRepository repository, TimeProvider timeProvider)
{
    public async Task<TrackingTodayResponse> GetTodayAsync(Guid userId, CancellationToken cancellationToken)
    {
        var date = UtcToday();
        var tracking = await repository.FindByDateAsync(userId, date, cancellationToken);
        return new TrackingTodayResponse(date, tracking is null ? null : DailyTrackingResponse.From(tracking));
    }

    public async Task<DailyTrackingResponse?> GetDateAsync(Guid userId, DateOnly date, CancellationToken cancellationToken)
    {
        var tracking = await repository.FindByDateAsync(userId, date, cancellationToken);
        return tracking is null ? null : DailyTrackingResponse.From(tracking);
    }

    public async Task<DailyTrackingResponse> UpdateTodayAsync(Guid userId, DailyTrackingPatchRequest request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var tracking = await repository.GetOrCreateAsync(userId, UtcToday(now), now, cancellationToken);
        var quality = request.SleepQuality switch
        {
            "very_poor" => SleepQuality.VeryPoor,
            "poor" => SleepQuality.Poor,
            "fair" => SleepQuality.Fair,
            "good" => SleepQuality.Good,
            "very_good" => SleepQuality.VeryGood,
            _ => (SleepQuality?)null
        };
        tracking.Update(request.SleepDurationMinutes, quality, request.MealsRecorded, request.FruitVegetablesIncluded,
            request.WaterCupsEstimate, request.RecreationalScreenTimeMinutes, request.SocialMediaTimeMinutes,
            request.ScreenFreeBeforeBed, request.ClearFields ?? [], now);
        await repository.SaveChangesAsync(cancellationToken);
        return DailyTrackingResponse.From(tracking);
    }

    public async Task<DailyTrackingResponse> AddActivityAsync(Guid userId, DateOnly date, ActivityRequest request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var tracking = await repository.GetOrCreateAsync(userId, date, now, cancellationToken);
        var activityType = request.ActivityType switch
        {
            "walking" => ActivityType.Walking,
            "running" => ActivityType.Running,
            "cycling" => ActivityType.Cycling,
            "strength_training" => ActivityType.StrengthTraining,
            "yoga" => ActivityType.Yoga,
            _ => ActivityType.Other
        };
        ActivityIntensity? intensity = request.Intensity is null ? null : Enum.Parse<ActivityIntensity>(request.Intensity, ignoreCase: true);
        var activity = tracking.AddActivity(activityType, request.DurationMinutes!.Value, intensity, now);
        repository.AddActivity(activity);
        await repository.SaveChangesAsync(cancellationToken);
        return DailyTrackingResponse.From(tracking);
    }

    public async Task<DailyTrackingResponse?> RemoveActivityAsync(Guid userId, DateOnly date, Guid activityId, CancellationToken cancellationToken)
    {
        var tracking = await repository.FindByDateAsync(userId, date, cancellationToken);
        if (tracking is null || !tracking.RemoveActivity(activityId, timeProvider.GetUtcNow())) return null;
        await repository.SaveChangesAsync(cancellationToken);
        return DailyTrackingResponse.From(tracking);
    }

    public async Task<DailyTrackingResponse> SetHabitAsync(Guid userId, DateOnly date, string habitCode, bool isCompleted, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var tracking = await repository.GetOrCreateAsync(userId, date, now, cancellationToken);
        var isNewHabit = tracking.Habits.All(entry => entry.HabitCode != habitCode);
        var habit = tracking.SetHabitCompletion(habitCode, isCompleted, now);
        if (isNewHabit) repository.AddHabit(habit);
        await repository.SaveChangesAsync(cancellationToken);
        return DailyTrackingResponse.From(tracking);
    }

    public async Task<TrackingHistoryResponse> GetHistoryAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var records = await repository.FindHistoryAsync(userId, page, pageSize + 1, cancellationToken);
        var hasMore = records.Count > pageSize;
        return new TrackingHistoryResponse(records.Take(pageSize).Select(DailyTrackingResponse.From).ToArray(), page, pageSize, hasMore);
    }

    public DateOnly UtcToday() => UtcToday(timeProvider.GetUtcNow());

    public IReadOnlyList<TrackingHabitOption> GetHabitCatalog() => DailyHabitCatalog.All
        .Select(habit => new TrackingHabitOption(habit.Code, habit.Title)).ToArray();

    private static DateOnly UtcToday(DateTimeOffset now) => DateOnly.FromDateTime(now.UtcDateTime);
}
