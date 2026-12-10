using System.Text.Json.Serialization;
using REBOOT.Domain.Challenges;

namespace REBOOT.Application.Challenges;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TaskCompletionRequest(bool? IsCompleted);

public sealed record ChallengeTaskResponse(Guid Id, int SortOrder, string Category, string Title, string Description, bool IsCompleted, DateTimeOffset? CompletedAt);
public sealed record ChallengeDayResponse(Guid Id, int DayNumber, string Phase, DateOnly Date, bool IsCompleted, IReadOnlyList<ChallengeTaskResponse> Tasks);
public sealed record ChallengeProgressResponse(int TotalDays, int CompletedDays, int TotalTasks, int CompletedTasks, int CompletionPercentage, string CurrentPhase, bool TodayCompleted);
public sealed record ChallengeResponse(Guid Id, DateOnly StartDate, DateOnly EndDate, string Status, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt, int CurrentDayNumber, string CurrentPhase, IReadOnlyList<ChallengeDayResponse> Days, ChallengeProgressResponse Progress)
{
    public static ChallengeResponse From(Challenge challenge, DateOnly today)
    {
        var days = challenge.Days.OrderBy(day => day.DayNumber).Select(day => new ChallengeDayResponse(
            day.Id, day.DayNumber, day.Phase.ToString(), day.Date, day.IsCompleted,
            day.Tasks.OrderBy(task => task.SortOrder).Select(task => new ChallengeTaskResponse(
                task.Id, task.SortOrder, task.Category.ToString(), task.Title, task.Description, task.IsCompleted, task.CompletedAt)).ToArray())).ToArray();
        var tasks = challenge.Days.SelectMany(day => day.Tasks).ToArray();
        var completedTasks = tasks.Count(task => task.IsCompleted);
        var todayDay = challenge.Days.SingleOrDefault(day => day.Date == today);
        var currentDay = challenge.CurrentDayNumber(today);
        return new ChallengeResponse(challenge.Id, challenge.StartDate, challenge.EndDate, challenge.Status.ToString(), challenge.CreatedAt,
            challenge.CompletedAt, currentDay, Challenge.GetPhase(currentDay).ToString(), days,
            new ChallengeProgressResponse(Challenge.DurationDays, challenge.Days.Count(day => day.IsCompleted), tasks.Length,
                completedTasks, tasks.Length == 0 ? 0 : (int)Math.Round(completedTasks * 100d / tasks.Length),
                Challenge.GetPhase(currentDay).ToString(), todayDay?.IsCompleted ?? false));
    }
}

public interface IChallengeRepository
{
    Task<bool> HasActiveChallengeAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> TryAddAsync(Challenge challenge, CancellationToken cancellationToken);
    Task<Challenge?> FindCurrentAsync(Guid userId, CancellationToken cancellationToken);
    Task<Challenge?> FindByTaskAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Challenge>> FindHistoryAsync(Guid userId, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public enum ChallengeStartResult { Started, AssessmentRequired, ActiveChallengeExists }
public enum ChallengeTaskResult { Updated, Unchanged, NotFound, FutureTask, ChallengeCompleted }

public interface IChallengeTaskGenerator
{
    Challenge Generate(Guid userId, REBOOT.Domain.Assessments.LifestyleAssessment assessment, DateOnly startDate, DateTimeOffset createdAt);
}
