namespace REBOOT.Domain.Assessments;

public sealed record LifestyleAssessmentAnswers(
    decimal AverageSleepHours,
    string BedtimeConsistency,
    string SleepQuality,
    string BedtimeScreenUse,
    int ActivityDaysPerWeek,
    int ActivityMinutesPerSession,
    string DailyMovement,
    string ExerciseExperience,
    string MealRegularity,
    string FruitVegetableFrequency,
    int WaterCupsPerDay,
    string FoodHabitChallenge,
    decimal RecreationalScreenHours,
    string SocialMediaFrequency,
    string PhoneBeforeSleep,
    string ScreenControlDifficulty,
    string SelfReportedStress,
    string RelaxationFrequency,
    string PerceivedStressManagement,
    IReadOnlyCollection<string> Goals);
