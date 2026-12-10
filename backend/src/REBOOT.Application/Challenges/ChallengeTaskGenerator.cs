using REBOOT.Domain.Assessments;
using REBOOT.Domain.Challenges;

namespace REBOOT.Application.Challenges;

public sealed record ChallengeTaskTemplate(ChallengeTaskCategory Category, string Title, string Description);

/// <summary>Deterministic MVP task templates. Thresholds are habit prompts, not clinical criteria.</summary>
public sealed class ChallengeTaskGenerator : IChallengeTaskGenerator
{
    private static readonly ChallengeTaskCategory[] CoreCategories =
    [ChallengeTaskCategory.Sleep, ChallengeTaskCategory.PhysicalActivity, ChallengeTaskCategory.Nutrition,
     ChallengeTaskCategory.DigitalWellbeing, ChallengeTaskCategory.MentalWellbeing];

    public Challenge Generate(Guid userId, LifestyleAssessment assessment, DateOnly startDate, DateTimeOffset createdAt)
    {
        var challengeId = Guid.NewGuid();
        var days = new List<ChallengeDay>(Challenge.DurationDays);
        for (var number = 1; number <= Challenge.DurationDays; number++)
        {
            var dayId = Guid.NewGuid();
            var phase = Challenge.GetPhase(number);
            var primaryCategory = CoreCategories[(number - 1) % CoreCategories.Length];
            var primary = BuildCoreTask(primaryCategory, assessment, phase);
            var goal = assessment.Goals.Count == 0 ? null : assessment.Goals[(number - 1) % assessment.Goals.Count];
            var secondary = goal is null
                ? BuildPhaseTask(phase)
                : BuildGoalTask(goal, phase);
            var tasks = new[]
            {
                ChallengeTask.Create(Guid.NewGuid(), dayId, 1, primary.Category, primary.Title, primary.Description),
                ChallengeTask.Create(Guid.NewGuid(), dayId, 2, secondary.Category, secondary.Title, secondary.Description)
            };
            days.Add(ChallengeDay.Create(dayId, challengeId, number, phase, startDate.AddDays(number - 1), tasks));
        }
        return Challenge.Create(challengeId, userId, startDate, createdAt, days);
    }

    private static ChallengeTaskTemplate BuildCoreTask(ChallengeTaskCategory category, LifestyleAssessment a, ChallengePhase phase)
    {
        var gradual = phase switch
        {
            ChallengePhase.Awareness => "Notice what already fits your day and try one small step.",
            ChallengePhase.Reset => "Choose a manageable routine improvement for today.",
            ChallengePhase.Strengthen => "Repeat a helpful action at a time that works for you.",
            _ => "Keep a sustainable version of this habit and note what you want to carry forward."
        };
        return category switch
        {
            ChallengeTaskCategory.Sleep when a.BedtimeScreenUse is "often" or "always" || a.PhoneBeforeSleep is "often" or "always" =>
                new(category, "Try a screen-free wind-down", $"Set your phone aside for a brief wind-down before bed. {gradual}"),
            ChallengeTaskCategory.Sleep when a.BedtimeConsistency is "varies" =>
                new(category, "Choose a steady bedtime cue", $"Pick a simple cue to begin winding down at a similar time. {gradual}"),
            ChallengeTaskCategory.Sleep => new(category, "Notice your sleep routine", $"Make a note of one part of your current bedtime routine. {gradual}"),
            ChallengeTaskCategory.PhysicalActivity when a.ActivityDaysPerWeek <= 2 =>
                new(category, "Take a gentle movement break", $"Try a short, comfortable walk or movement break suited to your ability. {gradual}"),
            ChallengeTaskCategory.PhysicalActivity =>
                new(category, "Keep your movement routine", $"Continue an activity you already enjoy at your usual comfortable pace. {gradual}"),
            ChallengeTaskCategory.Nutrition when a.MealRegularity is "sometimes_irregular" or "often_irregular" =>
                new(category, "Plan a regular meal", $"Choose a meal time that is practical for you and plan for it. {gradual}"),
            ChallengeTaskCategory.Nutrition when a.FruitVegetableFrequency is "less_than_daily" =>
                new(category, "Add produce to a familiar meal", $"Include a fruit or vegetable with a meal if available and suitable for you. {gradual}"),
            ChallengeTaskCategory.Nutrition when a.WaterCupsPerDay <= 2 =>
                new(category, "Add a water break", $"Pause for a water break if it fits your routine; no amount or target is prescribed. {gradual}"),
            ChallengeTaskCategory.Nutrition =>
                new(category, "Take a mindful water break", $"Pause for a water break when it fits your routine; no target is required. {gradual}"),
            ChallengeTaskCategory.DigitalWellbeing when a.RecreationalScreenHours >= 4 || a.PhoneBeforeSleep is "often" or "always" =>
                new(category, "Take a short screen-free pause", $"Set aside a brief screen-free window during a convenient part of your day. {gradual}"),
            ChallengeTaskCategory.DigitalWellbeing => new(category, "Notice your screen habits", $"Notice one moment when putting a screen aside feels useful. {gradual}"),
            ChallengeTaskCategory.MentalWellbeing when a.SelfReportedStress is "high" or "very_high" =>
                new(category, "Try a brief calming pause", $"If comfortable, take a few minutes for quiet breathing or another relaxing activity. This is optional and not treatment. {gradual}"),
            _ => new(category, "Make room for a mindful pause", $"Take a brief pause for an activity that helps you feel settled. {gradual}")
        };
    }

    private static ChallengeTaskTemplate BuildGoalTask(string goal, ChallengePhase phase)
    {
        var topic = goal switch
        {
            "improve_sleep" => (ChallengeTaskCategory.Sleep, "Support your sleep goal", "Choose one small bedtime routine step."),
            "increase_activity" => (ChallengeTaskCategory.PhysicalActivity, "Support your movement goal", "Choose comfortable movement that suits your current ability."),
            "improve_meal_consistency" => (ChallengeTaskCategory.Nutrition, "Support your nutrition goal", "Plan one balanced, familiar food choice without restrictive rules."),
            "reduce_screen_time" => (ChallengeTaskCategory.DigitalWellbeing, "Support your digital wellbeing goal", "Choose a brief screen-free moment."),
            "manage_stress" => (ChallengeTaskCategory.MentalWellbeing, "Support your wellbeing goal", "If comfortable, choose a brief relaxing activity; it is not treatment."),
            _ => (ChallengeTaskCategory.MentalWellbeing, "Make space for your personal goal", "Choose a small, practical action connected to a goal you selected.")
        };
        var progression = phase switch
        {
            ChallengePhase.Awareness => "Notice what is already working.",
            ChallengePhase.Reset => "Try one achievable adjustment.",
            ChallengePhase.Strengthen => "Repeat a step that felt manageable.",
            _ => "Decide how to keep this habit sustainable over the next 60 days."
        };
        return new(topic.Item1, topic.Item2, $"{topic.Item3} {progression}");
    }

    private static ChallengeTaskTemplate BuildPhaseTask(ChallengePhase phase) => phase switch
    {
        ChallengePhase.Awareness => new(ChallengeTaskCategory.PersonalGoals, "Reflect on today's habits", "Notice one lifestyle habit without judging yourself."),
        ChallengePhase.Reset => new(ChallengeTaskCategory.PersonalGoals, "Choose one helpful routine", "Pick a small routine change that feels achievable."),
        ChallengePhase.Strengthen => new(ChallengeTaskCategory.PersonalGoals, "Repeat a helpful choice", "Repeat one action that has felt manageable."),
        _ => new(ChallengeTaskCategory.PersonalGoals, "Plan your next 60 days", "Write down one sustainable habit you want to continue.")
    };
}
