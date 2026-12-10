using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace REBOOT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLifestyleAssessments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LifestyleAssessments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AverageSleepHours = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: false),
                    BedtimeConsistency = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    SleepQuality = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    BedtimeScreenUse = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ActivityDaysPerWeek = table.Column<int>(type: "int", nullable: false),
                    ActivityMinutesPerSession = table.Column<int>(type: "int", nullable: false),
                    DailyMovement = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ExerciseExperience = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    MealRegularity = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    FruitVegetableFrequency = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    WaterCupsPerDay = table.Column<int>(type: "int", nullable: false),
                    FoodHabitChallenge = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RecreationalScreenHours = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: false),
                    SocialMediaFrequency = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    PhoneBeforeSleep = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    ScreenControlDifficulty = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    SelfReportedStress = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    RelaxationFrequency = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PerceivedStressManagement = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Goals = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LifestyleAssessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LifestyleAssessments_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LifestyleAssessments_UserId",
                table: "LifestyleAssessments",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LifestyleAssessments");
        }
    }
}
