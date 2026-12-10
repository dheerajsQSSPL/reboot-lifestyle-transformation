using Microsoft.EntityFrameworkCore;
using REBOOT.Application.Analytics;
using REBOOT.Domain.Tracking;

namespace REBOOT.Infrastructure.Persistence;

public sealed class AnalyticsRepository(RebootDbContext dbContext) : IAnalyticsRepository
{
    public async Task<AnalyticsDataSnapshot> GetAsync(
        Guid userId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        var tracking = await dbContext.DailyTrackings.AsNoTracking()
            .Where(record => record.UserId == userId && record.TrackingDate >= startDate && record.TrackingDate <= endDate)
            .Select(record => new AnalyticsTrackingRecord(record.Id, record.TrackingDate, record.SleepDurationMinutes,
                record.MealsRecorded, record.FruitVegetablesIncluded, record.WaterCupsEstimate,
                record.RecreationalScreenTimeMinutes, record.ScreenFreeBeforeBed))
            .ToListAsync(cancellationToken);

        var activityTotals = await dbContext.ActivityEntries.AsNoTracking()
            .Where(entry => dbContext.DailyTrackings.Any(record => record.Id == entry.DailyTrackingId &&
                record.UserId == userId && record.TrackingDate >= startDate && record.TrackingDate <= endDate))
            .GroupBy(entry => new { entry.DailyTrackingId, entry.ActivityType })
            .Select(group => new { group.Key.DailyTrackingId, group.Key.ActivityType, Minutes = group.Sum(entry => entry.DurationMinutes) })
            .ToListAsync(cancellationToken);
        var habits = await dbContext.DailyHabitEntries.AsNoTracking()
            .Where(entry => dbContext.DailyTrackings.Any(record => record.Id == entry.DailyTrackingId &&
                record.UserId == userId && record.TrackingDate >= startDate && record.TrackingDate <= endDate))
            .Select(entry => new AnalyticsHabitRecord(entry.DailyTrackingId, entry.HabitCode, entry.IsCompleted, entry.CompletedAt))
            .ToListAsync(cancellationToken);
        var hasAssessment = await dbContext.LifestyleAssessments.AsNoTracking()
            .AnyAsync(assessment => assessment.UserId == userId, cancellationToken);
        return new AnalyticsDataSnapshot(tracking,
            activityTotals.Select(entry => new AnalyticsActivityRecord(entry.DailyTrackingId, ActivityCode(entry.ActivityType), entry.Minutes)).ToArray(),
            habits, hasAssessment);
    }

    private static string ActivityCode(ActivityType type) => type switch
    {
        ActivityType.Walking => "walking",
        ActivityType.Running => "running",
        ActivityType.Cycling => "cycling",
        ActivityType.StrengthTraining => "strength_training",
        ActivityType.Yoga => "yoga",
        _ => "other"
    };
}
