using REBOOT.Domain.Assessments;
using System.Text.Json.Serialization;

namespace REBOOT.Application.Assessments;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LifestyleAssessmentRequest
{
    public decimal? AverageSleepHours { get; init; }
    public string? BedtimeConsistency { get; init; }
    public string? SleepQuality { get; init; }
    public string? BedtimeScreenUse { get; init; }
    public int? ActivityDaysPerWeek { get; init; }
    public int? ActivityMinutesPerSession { get; init; }
    public string? DailyMovement { get; init; }
    public string? ExerciseExperience { get; init; }
    public string? MealRegularity { get; init; }
    public string? FruitVegetableFrequency { get; init; }
    public int? WaterCupsPerDay { get; init; }
    public string? FoodHabitChallenge { get; init; }
    public decimal? RecreationalScreenHours { get; init; }
    public string? SocialMediaFrequency { get; init; }
    public string? PhoneBeforeSleep { get; init; }
    public string? ScreenControlDifficulty { get; init; }
    public string? SelfReportedStress { get; init; }
    public string? RelaxationFrequency { get; init; }
    public string? PerceivedStressManagement { get; init; }
    public IReadOnlyCollection<string>? Goals { get; init; }

    public LifestyleAssessmentAnswers ToAnswers() => new(
        AverageSleepHours!.Value,
        BedtimeConsistency!,
        SleepQuality!,
        BedtimeScreenUse!,
        ActivityDaysPerWeek!.Value,
        ActivityMinutesPerSession!.Value,
        DailyMovement!,
        ExerciseExperience!,
        MealRegularity!,
        FruitVegetableFrequency!,
        WaterCupsPerDay!.Value,
        FoodHabitChallenge!,
        RecreationalScreenHours!.Value,
        SocialMediaFrequency!,
        PhoneBeforeSleep!,
        ScreenControlDifficulty!,
        SelfReportedStress!,
        RelaxationFrequency!,
        PerceivedStressManagement!,
        Goals!);
}

public sealed record LifestyleAssessmentResponse(
    Guid Id,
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
    IReadOnlyCollection<string> Goals,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static LifestyleAssessmentResponse From(LifestyleAssessment assessment) => new(
        assessment.Id,
        assessment.AverageSleepHours,
        assessment.BedtimeConsistency,
        assessment.SleepQuality,
        assessment.BedtimeScreenUse,
        assessment.ActivityDaysPerWeek,
        assessment.ActivityMinutesPerSession,
        assessment.DailyMovement,
        assessment.ExerciseExperience,
        assessment.MealRegularity,
        assessment.FruitVegetableFrequency,
        assessment.WaterCupsPerDay,
        assessment.FoodHabitChallenge,
        assessment.RecreationalScreenHours,
        assessment.SocialMediaFrequency,
        assessment.PhoneBeforeSleep,
        assessment.ScreenControlDifficulty,
        assessment.SelfReportedStress,
        assessment.RelaxationFrequency,
        assessment.PerceivedStressManagement,
        assessment.Goals.ToArray(),
        assessment.CreatedAt,
        assessment.UpdatedAt);
}

public interface ILifestyleAssessmentRepository
{
    Task<LifestyleAssessment?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> TryAddAsync(LifestyleAssessment assessment, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
