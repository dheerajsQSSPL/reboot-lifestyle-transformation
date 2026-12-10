namespace REBOOT.Domain.Tracking;

public sealed class ActivityEntry
{
    private ActivityEntry() { }

    private ActivityEntry(Guid id, Guid dailyTrackingId, ActivityType activityType, int durationMinutes, ActivityIntensity? intensity, DateTimeOffset createdAt)
    {
        Id = id;
        DailyTrackingId = dailyTrackingId;
        ActivityType = activityType;
        DurationMinutes = durationMinutes;
        Intensity = intensity;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid DailyTrackingId { get; private set; }
    public ActivityType ActivityType { get; private set; }
    public int DurationMinutes { get; private set; }
    public ActivityIntensity? Intensity { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static ActivityEntry Create(Guid id, Guid dailyTrackingId, ActivityType activityType, int durationMinutes, ActivityIntensity? intensity, DateTimeOffset createdAt)
    {
        if (!Enum.IsDefined(activityType)) throw new ArgumentOutOfRangeException(nameof(activityType));
        if (durationMinutes is < 1 or > 600) throw new ArgumentOutOfRangeException(nameof(durationMinutes));
        if (intensity is not null && !Enum.IsDefined(intensity.Value)) throw new ArgumentOutOfRangeException(nameof(intensity));
        return new ActivityEntry(id, dailyTrackingId, activityType, durationMinutes, intensity, createdAt);
    }
}
