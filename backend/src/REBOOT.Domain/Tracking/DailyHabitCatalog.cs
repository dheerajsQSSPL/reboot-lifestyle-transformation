namespace REBOOT.Domain.Tracking;

public static class DailyHabitCatalog
{
    public const string MorningRoutine = "morning_routine";
    public const string Walking = "walking";
    public const string Reading = "reading";
    public const string ScreenFree = "screen_free";
    public const string Relaxation = "relaxation";
    public const string BedtimeRoutine = "bedtime_routine";

    public static IReadOnlyList<(string Code, string Title)> All { get; } =
    [
        (MorningRoutine, "Morning routine"),
        (Walking, "Walking or movement"),
        (Reading, "Reading"),
        (ScreenFree, "Screen-free period"),
        (Relaxation, "Relaxation activity"),
        (BedtimeRoutine, "Consistent bedtime routine")
    ];

    public static bool IsSupported(string code) => All.Any(habit => habit.Code == code);
}
