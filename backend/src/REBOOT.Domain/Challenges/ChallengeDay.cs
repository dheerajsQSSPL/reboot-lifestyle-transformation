namespace REBOOT.Domain.Challenges;

public sealed class ChallengeDay
{
    private ChallengeDay() { }

    private ChallengeDay(
        Guid id,
        Guid challengeId,
        int dayNumber,
        ChallengePhase phase,
        DateOnly date,
        IReadOnlyCollection<ChallengeTask> tasks)
    {
        Id = id;
        ChallengeId = challengeId;
        DayNumber = dayNumber;
        Phase = phase;
        Date = date;
        Tasks = tasks.OrderBy(task => task.SortOrder).ToList();
    }

    public Guid Id { get; private set; }
    public Guid ChallengeId { get; private set; }
    public int DayNumber { get; private set; }
    public ChallengePhase Phase { get; private set; }
    public DateOnly Date { get; private set; }
    public List<ChallengeTask> Tasks { get; private set; } = [];

    public bool IsCompleted => Tasks.Count > 0 && Tasks.All(task => task.IsCompleted);

    public static ChallengeDay Create(
        Guid id,
        Guid challengeId,
        int dayNumber,
        ChallengePhase phase,
        DateOnly date,
        IReadOnlyCollection<ChallengeTask> tasks)
    {
        if (dayNumber is < 1 or > Challenge.DurationDays)
            throw new ArgumentOutOfRangeException(nameof(dayNumber));
        if (Challenge.GetPhase(dayNumber) != phase)
            throw new ArgumentException("The phase does not match the challenge day number.", nameof(phase));
        if (tasks.Count == 0 || tasks.Any(task => task.ChallengeDayId != id))
            throw new ArgumentException("A challenge day requires tasks assigned to that day.", nameof(tasks));
        if (tasks.Select(task => task.SortOrder).Distinct().Count() != tasks.Count)
            throw new ArgumentException("Task sort orders must be unique within a day.", nameof(tasks));

        return new ChallengeDay(id, challengeId, dayNumber, phase, date, tasks);
    }
}
