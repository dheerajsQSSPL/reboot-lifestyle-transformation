namespace REBOOT.Domain.Assessments;

public sealed class LifestyleAssessment
{
    private LifestyleAssessment() { }

    private LifestyleAssessment(Guid userId, LifestyleAssessmentAnswers answers, DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        CreatedAt = now;
        UpdatedAt = now;
        Apply(answers);
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public decimal AverageSleepHours { get; private set; }
    public string BedtimeConsistency { get; private set; } = string.Empty;
    public string SleepQuality { get; private set; } = string.Empty;
    public string BedtimeScreenUse { get; private set; } = string.Empty;
    public int ActivityDaysPerWeek { get; private set; }
    public int ActivityMinutesPerSession { get; private set; }
    public string DailyMovement { get; private set; } = string.Empty;
    public string ExerciseExperience { get; private set; } = string.Empty;
    public string MealRegularity { get; private set; } = string.Empty;
    public string FruitVegetableFrequency { get; private set; } = string.Empty;
    public int WaterCupsPerDay { get; private set; }
    public string FoodHabitChallenge { get; private set; } = string.Empty;
    public decimal RecreationalScreenHours { get; private set; }
    public string SocialMediaFrequency { get; private set; } = string.Empty;
    public string PhoneBeforeSleep { get; private set; } = string.Empty;
    public string ScreenControlDifficulty { get; private set; } = string.Empty;
    public string SelfReportedStress { get; private set; } = string.Empty;
    public string RelaxationFrequency { get; private set; } = string.Empty;
    public string PerceivedStressManagement { get; private set; } = string.Empty;
    public List<string> Goals { get; private set; } = [];
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static LifestyleAssessment Create(Guid userId, LifestyleAssessmentAnswers answers, DateTimeOffset now) =>
        new(userId, answers, now);

    public void Update(LifestyleAssessmentAnswers answers, DateTimeOffset now)
    {
        Apply(answers);
        UpdatedAt = now;
    }

    private void Apply(LifestyleAssessmentAnswers answers)
    {
        AverageSleepHours = answers.AverageSleepHours;
        BedtimeConsistency = answers.BedtimeConsistency;
        SleepQuality = answers.SleepQuality;
        BedtimeScreenUse = answers.BedtimeScreenUse;
        ActivityDaysPerWeek = answers.ActivityDaysPerWeek;
        ActivityMinutesPerSession = answers.ActivityMinutesPerSession;
        DailyMovement = answers.DailyMovement;
        ExerciseExperience = answers.ExerciseExperience;
        MealRegularity = answers.MealRegularity;
        FruitVegetableFrequency = answers.FruitVegetableFrequency;
        WaterCupsPerDay = answers.WaterCupsPerDay;
        FoodHabitChallenge = answers.FoodHabitChallenge;
        RecreationalScreenHours = answers.RecreationalScreenHours;
        SocialMediaFrequency = answers.SocialMediaFrequency;
        PhoneBeforeSleep = answers.PhoneBeforeSleep;
        ScreenControlDifficulty = answers.ScreenControlDifficulty;
        SelfReportedStress = answers.SelfReportedStress;
        RelaxationFrequency = answers.RelaxationFrequency;
        PerceivedStressManagement = answers.PerceivedStressManagement;
        Goals = answers.Goals.ToList();
    }
}
