namespace REBOOT.Domain.Challenges;

public enum ChallengeTaskUpdateResult
{
    Updated,
    Unchanged,
    TaskNotFound,
    FutureTask,
    ChallengeCompleted
}
