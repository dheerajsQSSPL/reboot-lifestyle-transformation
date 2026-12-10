namespace REBOOT.Domain.Challenges;

public sealed class Challenge
{
    public const int DurationDays = 30;

    private Challenge() { }

    private Challenge(
        Guid id,
        Guid userId,
        DateOnly startDate,
        DateTimeOffset createdAt,
        IReadOnlyCollection<ChallengeDay> days)
    {
        Id = id;
        UserId = userId;
        StartDate = startDate;
        EndDate = startDate.AddDays(DurationDays - 1);
        Status = ChallengeStatus.Active;
        CreatedAt = createdAt;
        Days = days.OrderBy(day => day.DayNumber).ToList();
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public ChallengeStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public List<ChallengeDay> Days { get; private set; } = [];

    public int CurrentDayNumber(DateOnly today)
    {
        if (today < StartDate) return 1;
        if (today > EndDate) return DurationDays;
        return today.DayNumber - StartDate.DayNumber + 1;
    }

    public static Challenge Create(
        Guid id,
        Guid userId,
        DateOnly startDate,
        DateTimeOffset createdAt,
        IReadOnlyCollection<ChallengeDay> days)
    {
        if (days.Count != DurationDays)
            throw new ArgumentException($"A challenge must contain exactly {DurationDays} days.", nameof(days));

        var orderedDays = days.OrderBy(day => day.DayNumber).ToArray();
        for (var index = 0; index < orderedDays.Length; index++)
        {
            var expectedDayNumber = index + 1;
            var day = orderedDays[index];
            if (day.ChallengeId != id || day.DayNumber != expectedDayNumber ||
                day.Date != startDate.AddDays(expectedDayNumber - 1) ||
                day.Phase != GetPhase(expectedDayNumber))
            {
                throw new ArgumentException("Challenge days must have sequential numbers, dates, phases, and ownership.", nameof(days));
            }
        }

        return new Challenge(id, userId, startDate, createdAt, orderedDays);
    }

    public static ChallengePhase GetPhase(int dayNumber) => dayNumber switch
    {
        >= 1 and <= 7 => ChallengePhase.Awareness,
        >= 8 and <= 14 => ChallengePhase.Reset,
        >= 15 and <= 21 => ChallengePhase.Strengthen,
        >= 22 and <= 30 => ChallengePhase.Sustain,
        _ => throw new ArgumentOutOfRangeException(nameof(dayNumber))
    };

    public ChallengeTaskUpdateResult SetTaskCompletion(
        Guid taskId,
        bool isCompleted,
        DateOnly today,
        DateTimeOffset now)
    {
        if (Status == ChallengeStatus.Completed)
            return ChallengeTaskUpdateResult.ChallengeCompleted;

        var day = Days.SingleOrDefault(candidate => candidate.Tasks.Any(task => task.Id == taskId));
        if (day is null)
            return ChallengeTaskUpdateResult.TaskNotFound;
        if (day.Date > today)
            return ChallengeTaskUpdateResult.FutureTask;

        var task = day.Tasks.Single(candidate => candidate.Id == taskId);
        if (!task.SetCompletion(isCompleted, now))
            return ChallengeTaskUpdateResult.Unchanged;

        RefreshCompletion(today, now);
        return ChallengeTaskUpdateResult.Updated;
    }

    public bool RefreshCompletion(DateOnly today, DateTimeOffset now)
    {
        if (Status == ChallengeStatus.Completed || today < EndDate ||
            Days.Any(day => !day.IsCompleted))
            return false;

        Status = ChallengeStatus.Completed;
        CompletedAt = now;
        return true;
    }
}
