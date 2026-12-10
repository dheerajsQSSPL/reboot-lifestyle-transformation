using REBOOT.Application.Analytics;
using REBOOT.Application.Assessments;
using REBOOT.Application.Challenges;

namespace REBOOT.Application.Coach;

public sealed class CoachContextPreparer(
    ILifestyleAssessmentRepository assessments,
    ChallengeService challenges,
    AnalyticsService analytics,
    TimeProvider timeProvider) : ICoachContextPreparer
{
    public async Task<CoachContext> PrepareAsync(
        Guid userId, string period, CoachContextScope scope, CancellationToken cancellationToken)
    {
        if (period is not ("7d" or "30d"))
            throw new ArgumentOutOfRangeException(nameof(period), "Coach context supports 7d and 30d periods.");

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var days = period == "7d" ? 7 : 30;
        var start = today.AddDays(1 - days);
        var includeProgress = scope.HasFlag(CoachContextScope.Progress);
        var includeDailySuggestions = scope.HasFlag(CoachContextScope.DailySuggestions);
        var includeAssessment = includeDailySuggestions || includeProgress ||
            scope.HasFlag(CoachContextScope.Sleep) || scope.HasFlag(CoachContextScope.Activity) ||
            scope.HasFlag(CoachContextScope.Nutrition) || scope.HasFlag(CoachContextScope.DigitalWellbeing) ||
            scope.HasFlag(CoachContextScope.Habits);
        var assessment = includeAssessment
            ? await assessments.FindByUserIdAsync(userId, cancellationToken)
            : null;
        var includeChallenge = scope.HasFlag(CoachContextScope.Challenge) || scope.HasFlag(CoachContextScope.Progress);
        var challenge = includeChallenge
            ? await challenges.GetCurrentAsync(userId, cancellationToken)
            : null;
        var includeTracking = includeProgress || scope.HasFlag(CoachContextScope.Sleep) ||
            scope.HasFlag(CoachContextScope.Activity) || scope.HasFlag(CoachContextScope.Nutrition) ||
            scope.HasFlag(CoachContextScope.DigitalWellbeing) || scope.HasFlag(CoachContextScope.Habits);
        var overview = includeTracking
            ? await analytics.GetOverviewAsync(userId, period, cancellationToken)
            : null;

        var assessmentContext = assessment is null ? null : new CoachAssessmentContext(
            scope.HasFlag(CoachContextScope.Sleep) ? assessment.AverageSleepHours : null,
            scope.HasFlag(CoachContextScope.Sleep) ? assessment.BedtimeConsistency : null,
            scope.HasFlag(CoachContextScope.Activity) ? assessment.DailyMovement : null,
            scope.HasFlag(CoachContextScope.Activity) ? assessment.ExerciseExperience : null,
            scope.HasFlag(CoachContextScope.Nutrition) ? assessment.MealRegularity : null,
            scope.HasFlag(CoachContextScope.Nutrition) ? assessment.FruitVegetableFrequency : null,
            scope.HasFlag(CoachContextScope.Nutrition) ? assessment.WaterCupsPerDay : null,
            scope.HasFlag(CoachContextScope.DigitalWellbeing) ? assessment.RecreationalScreenHours : null,
            scope.HasFlag(CoachContextScope.Habits) ? assessment.SelfReportedStress : null,
            scope.HasFlag(CoachContextScope.Habits) ? assessment.RelaxationFrequency : null);
        var todayChallengeDay = challenge?.Days.SingleOrDefault(day => day.Date == today);
        var challengeContext = challenge is null ? null : new CoachChallengeContext(
            challenge.CurrentDayNumber,
            challenge.Progress.TotalDays,
            challenge.Progress.CompletedDays,
            challenge.Progress.CompletedTasks,
            challenge.Progress.TotalTasks,
            challenge.Progress.CompletionPercentage,
            challenge.CurrentPhase,
            challenge.Status,
            todayChallengeDay?.Tasks.Count(task => task.IsCompleted) ?? 0,
            todayChallengeDay?.Tasks.Count ?? 0,
            todayChallengeDay?.Tasks.Select(task => task.Title).ToArray() ?? []);
        var metrics = overview?.Metrics;
        var includeGoals = includeProgress || includeDailySuggestions;
        var goals = assessment?.Goals.Where(goal => includeGoals || IsGoalRelevant(goal, scope)).ToArray() ?? [];
        var habits = scope.HasFlag(CoachContextScope.Habits) || includeProgress
            ? overview?.HabitBreakdown.Where(habit => habit.Entries > 0).Take(3)
                .Select(habit => new CoachHabitContext(habit.Title, habit.Entries, habit.Completed)).ToArray() ?? []
            : [];
        var progress = metrics is null ? null : new CoachProgressContext(
            days,
            includeProgress ? metrics.TrackingDays : null,
            includeProgress ? metrics.DaysWithoutTracking : null,
            includeProgress || scope.HasFlag(CoachContextScope.Sleep) ? metrics.SleepRecordedDays : null,
            includeProgress || scope.HasFlag(CoachContextScope.Sleep) ? metrics.AverageSleepMinutes : null,
            includeProgress || scope.HasFlag(CoachContextScope.Activity) ? metrics.ActivityDays : null,
            includeProgress || scope.HasFlag(CoachContextScope.Activity) ? metrics.TotalActivityMinutes : null,
            includeProgress || scope.HasFlag(CoachContextScope.Nutrition) ? metrics.NutritionDays : null,
            includeProgress || scope.HasFlag(CoachContextScope.Nutrition) ? metrics.FruitVegetableRecordedDays : null,
            includeProgress || scope.HasFlag(CoachContextScope.Nutrition) ? metrics.HydrationRecordedDays : null,
            includeProgress || scope.HasFlag(CoachContextScope.DigitalWellbeing) ? metrics.ScreenRecordedDays : null,
            includeProgress || scope.HasFlag(CoachContextScope.DigitalWellbeing) ? metrics.AverageRecreationalScreenMinutes : null,
            includeProgress || scope.HasFlag(CoachContextScope.Habits) ? metrics.HabitEntries : null,
            includeProgress || scope.HasFlag(CoachContextScope.Habits) ? metrics.CompletedHabitEntries : null,
            includeProgress || scope.HasFlag(CoachContextScope.Habits) ? metrics.HabitCompletionPercent : null,
            habits);

        return new CoachContext($"{start:yyyy-MM-dd} through {today:yyyy-MM-dd} UTC",
            goals, assessmentContext, challengeContext, progress);
    }

    private static bool IsGoalRelevant(string goal, CoachContextScope scope) => goal switch
    {
        "improve_sleep" => scope.HasFlag(CoachContextScope.Sleep),
        "increase_activity" => scope.HasFlag(CoachContextScope.Activity),
        "improve_meal_consistency" => scope.HasFlag(CoachContextScope.Nutrition),
        "reduce_screen_time" => scope.HasFlag(CoachContextScope.DigitalWellbeing),
        "manage_stress" or "build_daily_routines" => scope.HasFlag(CoachContextScope.Habits),
        _ => false
    };
}
