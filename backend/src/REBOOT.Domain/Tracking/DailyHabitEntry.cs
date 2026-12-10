namespace REBOOT.Domain.Tracking;

public sealed class DailyHabitEntry
{
    private DailyHabitEntry() { }

    private DailyHabitEntry(Guid id, Guid dailyTrackingId, string habitCode, bool isCompleted, DateTimeOffset? completedAt)
    {
        Id = id;
        DailyTrackingId = dailyTrackingId;
        HabitCode = habitCode;
        IsCompleted = isCompleted;
        CompletedAt = completedAt;
    }

    public Guid Id { get; private set; }
    public Guid DailyTrackingId { get; private set; }
    public string HabitCode { get; private set; } = string.Empty;
    public bool IsCompleted { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public static DailyHabitEntry Create(Guid id, Guid dailyTrackingId, string habitCode, bool isCompleted, DateTimeOffset now)
    {
        if (!DailyHabitCatalog.IsSupported(habitCode)) throw new ArgumentException("Unsupported habit code.", nameof(habitCode));
        return new DailyHabitEntry(id, dailyTrackingId, habitCode, isCompleted, isCompleted ? now : null);
    }

    public bool SetCompletion(bool isCompleted, DateTimeOffset now)
    {
        if (IsCompleted == isCompleted) return false;
        IsCompleted = isCompleted;
        CompletedAt = isCompleted ? now : null;
        return true;
    }
}
