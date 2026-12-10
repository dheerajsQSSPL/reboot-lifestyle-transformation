using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Text.Json;
using REBOOT.Domain.Assessments;
using REBOOT.Domain.Users;
using REBOOT.Domain.Challenges;
using REBOOT.Domain.Tracking;

namespace REBOOT.Infrastructure.Persistence;

/// <summary>
/// Persistence boundary for REBOOT. Add entities and mappings after the product requirements define them.
/// </summary>
public sealed class RebootDbContext(DbContextOptions<RebootDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<LifestyleAssessment> LifestyleAssessments => Set<LifestyleAssessment>();
    public DbSet<Challenge> Challenges => Set<Challenge>();
    public DbSet<DailyTracking> DailyTrackings => Set<DailyTracking>();
    public DbSet<ActivityEntry> ActivityEntries => Set<ActivityEntry>();
    public DbSet<DailyHabitEntry> DailyHabitEntries => Set<DailyHabitEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.FullName).HasMaxLength(100).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(254).IsRequired();
            entity.HasIndex(user => user.Email).IsUnique();
            entity.Property(user => user.PasswordHash).HasMaxLength(512).IsRequired();
            entity.Property(user => user.CreatedAt).IsRequired();
            entity.Property(user => user.IsActive).IsRequired();
            entity.Property(user => user.LifestyleCoachConsentGranted).HasDefaultValue(false).IsRequired();
            entity.Property(user => user.LifestyleCoachConsentUpdatedAt);
            entity.Property(user => user.LifestyleCoachConsentPolicyVersion).HasMaxLength(32);
        });

        var goalsComparer = new ValueComparer<List<string>>(
            (left, right) => left!.SequenceEqual(right!),
            goals => goals.Aggregate(0, (hash, goal) => HashCode.Combine(hash, goal.GetHashCode())),
            goals => goals.ToList());

        modelBuilder.Entity<LifestyleAssessment>(entity =>
        {
            entity.ToTable("LifestyleAssessments");
            entity.HasKey(assessment => assessment.Id);
            entity.HasOne<User>().WithMany().HasForeignKey(assessment => assessment.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(assessment => assessment.UserId).IsUnique();
            entity.Property(assessment => assessment.AverageSleepHours).HasPrecision(4, 1).IsRequired();
            entity.Property(assessment => assessment.BedtimeConsistency).HasMaxLength(32).IsRequired();
            entity.Property(assessment => assessment.SleepQuality).HasMaxLength(24).IsRequired();
            entity.Property(assessment => assessment.BedtimeScreenUse).HasMaxLength(24).IsRequired();
            entity.Property(assessment => assessment.ActivityDaysPerWeek).IsRequired();
            entity.Property(assessment => assessment.ActivityMinutesPerSession).IsRequired();
            entity.Property(assessment => assessment.DailyMovement).HasMaxLength(24).IsRequired();
            entity.Property(assessment => assessment.ExerciseExperience).HasMaxLength(24).IsRequired();
            entity.Property(assessment => assessment.MealRegularity).HasMaxLength(32).IsRequired();
            entity.Property(assessment => assessment.FruitVegetableFrequency).HasMaxLength(24).IsRequired();
            entity.Property(assessment => assessment.WaterCupsPerDay).IsRequired();
            entity.Property(assessment => assessment.FoodHabitChallenge).HasMaxLength(32).IsRequired();
            entity.Property(assessment => assessment.RecreationalScreenHours).HasPrecision(4, 1).IsRequired();
            entity.Property(assessment => assessment.SocialMediaFrequency).HasMaxLength(24).IsRequired();
            entity.Property(assessment => assessment.PhoneBeforeSleep).HasMaxLength(24).IsRequired();
            entity.Property(assessment => assessment.ScreenControlDifficulty).HasMaxLength(24).IsRequired();
            entity.Property(assessment => assessment.SelfReportedStress).HasMaxLength(24).IsRequired();
            entity.Property(assessment => assessment.RelaxationFrequency).HasMaxLength(32).IsRequired();
            entity.Property(assessment => assessment.PerceivedStressManagement).HasMaxLength(32).IsRequired();
            var goals = entity.Property(assessment => assessment.Goals)
                .HasConversion(
                    values => JsonSerializer.Serialize(values, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null) ?? new List<string>())
                .HasColumnType("nvarchar(max)")
                .IsRequired();
            goals.Metadata.SetValueComparer(goalsComparer);
            entity.Property(assessment => assessment.CreatedAt).IsRequired();
            entity.Property(assessment => assessment.UpdatedAt).IsRequired();
        });

        modelBuilder.Entity<Challenge>(entity =>
        {
            entity.ToTable("Challenges", table => table.HasCheckConstraint("CK_Challenges_Dates", "DATEDIFF(day, [StartDate], [EndDate]) = 29"));
            entity.HasKey(challenge => challenge.Id);
            entity.HasOne<User>().WithMany().HasForeignKey(challenge => challenge.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(challenge => challenge.Days).WithOne().HasForeignKey(day => day.ChallengeId).OnDelete(DeleteBehavior.Cascade);
            entity.Property(challenge => challenge.StartDate).HasColumnType("date").IsRequired();
            entity.Property(challenge => challenge.EndDate).HasColumnType("date").IsRequired();
            entity.Property(challenge => challenge.Status).IsRequired();
            entity.HasIndex(challenge => challenge.UserId).IsUnique().HasFilter("[Status] = 1");
        });
        modelBuilder.Entity<ChallengeDay>(entity =>
        {
            entity.ToTable("ChallengeDays", table => table.HasCheckConstraint("CK_ChallengeDays_Number", "[DayNumber] BETWEEN 1 AND 30"));
            entity.HasKey(day => day.Id);
            entity.HasMany(day => day.Tasks).WithOne().HasForeignKey(task => task.ChallengeDayId).OnDelete(DeleteBehavior.Cascade);
            entity.Property(day => day.Date).HasColumnType("date").IsRequired();
            entity.Property(day => day.Phase).HasConversion<string>().HasMaxLength(16).IsRequired();
            entity.HasIndex(day => new { day.ChallengeId, day.DayNumber }).IsUnique();
        });
        modelBuilder.Entity<ChallengeTask>(entity =>
        {
            entity.ToTable("ChallengeTasks", table => table.HasCheckConstraint("CK_ChallengeTasks_SortOrder", "[SortOrder] > 0"));
            entity.HasKey(task => task.Id);
            entity.Property(task => task.Category).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(task => task.Title).HasMaxLength(100).IsRequired();
            entity.Property(task => task.Description).HasMaxLength(500).IsRequired();
            entity.HasIndex(task => new { task.ChallengeDayId, task.SortOrder }).IsUnique();
        });
        modelBuilder.Entity<DailyTracking>(entity =>
        {
            entity.ToTable("DailyTrackings", table => table.HasCheckConstraint("CK_DailyTrackings_Ranges",
                "([SleepDurationMinutes] IS NULL OR [SleepDurationMinutes] BETWEEN 0 AND 1440) AND " +
                "([MealsRecorded] IS NULL OR [MealsRecorded] BETWEEN 0 AND 12) AND " +
                "([WaterCupsEstimate] IS NULL OR [WaterCupsEstimate] BETWEEN 0 AND 24) AND " +
                "([RecreationalScreenTimeMinutes] IS NULL OR [RecreationalScreenTimeMinutes] BETWEEN 0 AND 1080) AND " +
                "([SocialMediaTimeMinutes] IS NULL OR [SocialMediaTimeMinutes] BETWEEN 0 AND 1080)"));
            entity.HasKey(record => record.Id);
            entity.HasOne<User>().WithMany().HasForeignKey(record => record.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(record => record.Activities).WithOne().HasForeignKey(activity => activity.DailyTrackingId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(record => record.Habits).WithOne().HasForeignKey(habit => habit.DailyTrackingId).OnDelete(DeleteBehavior.Cascade);
            entity.Property(record => record.TrackingDate).HasColumnType("date").IsRequired();
            entity.Property(record => record.SleepQuality).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(record => new { record.UserId, record.TrackingDate }).IsUnique();
        });
        modelBuilder.Entity<ActivityEntry>(entity =>
        {
            entity.ToTable("ActivityEntries", table => table.HasCheckConstraint("CK_ActivityEntries_Duration", "[DurationMinutes] BETWEEN 1 AND 600"));
            entity.HasKey(activity => activity.Id);
            entity.Property(activity => activity.ActivityType).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(activity => activity.Intensity).HasConversion<string>().HasMaxLength(16);
            entity.Property(activity => activity.CreatedAt).IsRequired();
            entity.HasIndex(activity => activity.DailyTrackingId);
        });
        modelBuilder.Entity<DailyHabitEntry>(entity =>
        {
            entity.ToTable("DailyHabitEntries", table => table.HasCheckConstraint("CK_DailyHabitEntries_Code",
                "[HabitCode] IN ('morning_routine','walking','reading','screen_free','relaxation','bedtime_routine')"));
            entity.HasKey(habit => habit.Id);
            entity.Property(habit => habit.HabitCode).HasMaxLength(32).IsRequired();
            entity.HasIndex(habit => new { habit.DailyTrackingId, habit.HabitCode }).IsUnique();
        });
    }
}
