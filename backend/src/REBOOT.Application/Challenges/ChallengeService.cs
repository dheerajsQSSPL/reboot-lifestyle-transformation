using REBOOT.Application.Assessments;
using REBOOT.Domain.Challenges;

namespace REBOOT.Application.Challenges;

public sealed class ChallengeService(
    ILifestyleAssessmentRepository assessments,
    IChallengeRepository challenges,
    IChallengeTaskGenerator generator,
    TimeProvider timeProvider)
{
    public async Task<ChallengeStartResult> StartAsync(Guid userId, CancellationToken cancellationToken)
    {
        var assessment = await assessments.FindByUserIdAsync(userId, cancellationToken);
        if (assessment is null) return ChallengeStartResult.AssessmentRequired;
        if (await challenges.HasActiveChallengeAsync(userId, cancellationToken)) return ChallengeStartResult.ActiveChallengeExists;
        var now = timeProvider.GetUtcNow();
        var challenge = generator.Generate(userId, assessment, DateOnly.FromDateTime(now.UtcDateTime), now);
        return await challenges.TryAddAsync(challenge, cancellationToken) ? ChallengeStartResult.Started : ChallengeStartResult.ActiveChallengeExists;
    }

    public async Task<ChallengeResponse?> GetCurrentAsync(Guid userId, CancellationToken cancellationToken)
    {
        var challenge = await challenges.FindCurrentAsync(userId, cancellationToken);
        if (challenge is null) return null;
        var now = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        if (challenge.RefreshCompletion(today, now))
            await challenges.SaveChangesAsync(cancellationToken);
        return ChallengeResponse.From(challenge, today);
    }

    public async Task<ChallengeDayResponse?> GetTodayAsync(Guid userId, CancellationToken cancellationToken)
    {
        var challenge = await challenges.FindCurrentAsync(userId, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        if (challenge?.RefreshCompletion(today, now) == true)
            await challenges.SaveChangesAsync(cancellationToken);
        var day = challenge?.Days.SingleOrDefault(candidate => candidate.Date == today);
        return day is null ? null : ChallengeResponse.From(challenge!, today).Days.Single(result => result.Id == day.Id);
    }

    public async Task<IReadOnlyList<ChallengeResponse>> GetHistoryAsync(Guid userId, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        return (await challenges.FindHistoryAsync(userId, cancellationToken)).Select(challenge => ChallengeResponse.From(challenge, today)).ToArray();
    }

    public async Task<(ChallengeTaskResult Result, ChallengeResponse? Challenge)> SetTaskCompletionAsync(Guid userId, Guid taskId, bool isCompleted, CancellationToken cancellationToken)
    {
        var challenge = await challenges.FindByTaskAsync(userId, taskId, cancellationToken);
        if (challenge is null) return (ChallengeTaskResult.NotFound, null);
        var now = timeProvider.GetUtcNow();
        var result = challenge.SetTaskCompletion(taskId, isCompleted, DateOnly.FromDateTime(now.UtcDateTime), now);
        if (result == ChallengeTaskUpdateResult.Updated) await challenges.SaveChangesAsync(cancellationToken);
        return (result switch
        {
            ChallengeTaskUpdateResult.Updated => ChallengeTaskResult.Updated,
            ChallengeTaskUpdateResult.Unchanged => ChallengeTaskResult.Unchanged,
            ChallengeTaskUpdateResult.FutureTask => ChallengeTaskResult.FutureTask,
            ChallengeTaskUpdateResult.ChallengeCompleted => ChallengeTaskResult.ChallengeCompleted,
            _ => ChallengeTaskResult.NotFound
        }, ChallengeResponse.From(challenge, DateOnly.FromDateTime(now.UtcDateTime)));
    }
}
