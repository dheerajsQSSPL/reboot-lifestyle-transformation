namespace REBOOT.Domain.Challenges;

public sealed class ChallengeTask
{
    private ChallengeTask() { }

    private ChallengeTask(
        Guid id,
        Guid challengeDayId,
        int sortOrder,
        ChallengeTaskCategory category,
        string title,
        string description)
    {
        Id = id;
        ChallengeDayId = challengeDayId;
        SortOrder = sortOrder;
        Category = category;
        Title = title;
        Description = description;
    }

    public Guid Id { get; private set; }
    public Guid ChallengeDayId { get; private set; }
    public int SortOrder { get; private set; }
    public ChallengeTaskCategory Category { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsCompleted { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public static ChallengeTask Create(
        Guid id,
        Guid challengeDayId,
        int sortOrder,
        ChallengeTaskCategory category,
        string title,
        string description)
    {
        if (sortOrder < 1)
            throw new ArgumentOutOfRangeException(nameof(sortOrder));
        if (string.IsNullOrWhiteSpace(title) || title.Length > 100)
            throw new ArgumentException("A task title of 1 to 100 characters is required.", nameof(title));
        if (string.IsNullOrWhiteSpace(description) || description.Length > 500)
            throw new ArgumentException("A task description of 1 to 500 characters is required.", nameof(description));

        return new ChallengeTask(id, challengeDayId, sortOrder, category, title.Trim(), description.Trim());
    }

    internal bool SetCompletion(bool isCompleted, DateTimeOffset now)
    {
        if (IsCompleted == isCompleted)
            return false;

        IsCompleted = isCompleted;
        CompletedAt = isCompleted ? now : null;
        return true;
    }
}
