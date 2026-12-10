namespace REBOOT.Application.Assessments;

public static class LifestyleAssessmentValidator
{
    private static readonly (string Field, Func<LifestyleAssessmentRequest, string?> Value, string[] Allowed)[] Choices =
    [
        (nameof(LifestyleAssessmentRequest.BedtimeConsistency), request => request.BedtimeConsistency, ["consistent", "mostly_consistent", "varies"]),
        (nameof(LifestyleAssessmentRequest.SleepQuality), request => request.SleepQuality, ["very_poor", "poor", "fair", "good", "very_good"]),
        (nameof(LifestyleAssessmentRequest.BedtimeScreenUse), request => request.BedtimeScreenUse, ["never", "rarely", "sometimes", "often", "always"]),
        (nameof(LifestyleAssessmentRequest.DailyMovement), request => request.DailyMovement, ["mostly_sitting", "some_movement", "active", "very_active"]),
        (nameof(LifestyleAssessmentRequest.ExerciseExperience), request => request.ExerciseExperience, ["new", "returning", "regular"]),
        (nameof(LifestyleAssessmentRequest.MealRegularity), request => request.MealRegularity, ["usually_regular", "sometimes_irregular", "often_irregular"]),
        (nameof(LifestyleAssessmentRequest.FruitVegetableFrequency), request => request.FruitVegetableFrequency, ["less_than_daily", "1_to_2_daily", "3_to_4_daily", "5_or_more_daily"]),
        (nameof(LifestyleAssessmentRequest.FoodHabitChallenge), request => request.FoodHabitChallenge, ["planning", "time", "variety", "remembering", "no_major_challenge"]),
        (nameof(LifestyleAssessmentRequest.SocialMediaFrequency), request => request.SocialMediaFrequency, ["rarely", "some_days", "daily", "many_times_daily"]),
        (nameof(LifestyleAssessmentRequest.PhoneBeforeSleep), request => request.PhoneBeforeSleep, ["never", "sometimes", "often", "always"]),
        (nameof(LifestyleAssessmentRequest.ScreenControlDifficulty), request => request.ScreenControlDifficulty, ["not_at_all", "a_little", "somewhat", "often"]),
        (nameof(LifestyleAssessmentRequest.SelfReportedStress), request => request.SelfReportedStress, ["low", "moderate", "high", "very_high"]),
        (nameof(LifestyleAssessmentRequest.RelaxationFrequency), request => request.RelaxationFrequency, ["never", "less_than_weekly", "weekly", "several_times_weekly", "daily"]),
        (nameof(LifestyleAssessmentRequest.PerceivedStressManagement), request => request.PerceivedStressManagement, ["very_difficult", "difficult", "mostly_manageable", "manageable"])
    ];

    public static IReadOnlyDictionary<string, string[]> Validate(LifestyleAssessmentRequest request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        if (request.AverageSleepHours is null or < 1 or > 16 || request.AverageSleepHours.Value % 0.5m != 0)
            Add(errors, nameof(request.AverageSleepHours), "Enter an average from 1 to 16 hours in half-hour increments.");
        if (request.ActivityDaysPerWeek is null or < 0 or > 7)
            Add(errors, nameof(request.ActivityDaysPerWeek), "Choose a value from 0 to 7 days.");
        if (request.ActivityMinutesPerSession is null or < 0 or > 300)
            Add(errors, nameof(request.ActivityMinutesPerSession), "Choose a value from 0 to 300 minutes.");
        if (request.WaterCupsPerDay is null or < 0 or > 24)
            Add(errors, nameof(request.WaterCupsPerDay), "Enter an estimate from 0 to 24 cups.");
        if (request.RecreationalScreenHours is null or < 0 or > 18 || request.RecreationalScreenHours.Value % 0.5m != 0)
            Add(errors, nameof(request.RecreationalScreenHours), "Enter an estimate from 0 to 18 hours in half-hour increments.");

        foreach (var (field, getValue, allowedValues) in Choices)
        {
            var value = getValue(request);
            if (value is null || !allowedValues.Contains(value, StringComparer.Ordinal))
                Add(errors, field, "Choose one of the listed answers.");
        }

        var allowedGoals = new HashSet<string>(
            ["improve_sleep", "increase_activity", "improve_meal_consistency", "reduce_screen_time", "manage_stress", "build_daily_routines"],
            StringComparer.Ordinal);
        var goals = request.Goals;
        if (goals is null || goals.Count is < 1 or > 6 ||
            goals.Any(goal => !allowedGoals.Contains(goal)) ||
            goals.Distinct(StringComparer.Ordinal).Count() != goals.Count)
        {
            Add(errors, nameof(request.Goals), "Select one or more different goals from the list.");
        }

        return errors;
    }

    private static void Add(IDictionary<string, string[]> errors, string field, string message) =>
        errors[field] = [message];
}
