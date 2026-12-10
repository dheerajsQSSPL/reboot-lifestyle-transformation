using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Text.Json;
using REBOOT.Domain.Assessments;
using REBOOT.Domain.Users;
using REBOOT.Domain.Challenges;

namespace REBOOT.Infrastructure.Persistence;

/// <summary>
/// Persistence boundary for REBOOT. Add entities and mappings after the product requirements define them.
/// </summary>
public sealed class RebootDbContext(DbContextOptions<RebootDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<LifestyleAssessment> LifestyleAssessments => Set<LifestyleAssessment>();
    public DbSet<Challenge> Challenges => Set<Challenge>();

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
    }
}
