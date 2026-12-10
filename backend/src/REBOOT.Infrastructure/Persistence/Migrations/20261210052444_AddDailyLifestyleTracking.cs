using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace REBOOT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyLifestyleTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DailyTrackings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrackingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    SleepDurationMinutes = table.Column<int>(type: "int", nullable: true),
                    SleepQuality = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    MealsRecorded = table.Column<int>(type: "int", nullable: true),
                    FruitVegetablesIncluded = table.Column<bool>(type: "bit", nullable: true),
                    WaterCupsEstimate = table.Column<int>(type: "int", nullable: true),
                    RecreationalScreenTimeMinutes = table.Column<int>(type: "int", nullable: true),
                    SocialMediaTimeMinutes = table.Column<int>(type: "int", nullable: true),
                    ScreenFreeBeforeBed = table.Column<bool>(type: "bit", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyTrackings", x => x.Id);
                    table.CheckConstraint("CK_DailyTrackings_Ranges", "([SleepDurationMinutes] IS NULL OR [SleepDurationMinutes] BETWEEN 0 AND 1440) AND ([MealsRecorded] IS NULL OR [MealsRecorded] BETWEEN 0 AND 12) AND ([WaterCupsEstimate] IS NULL OR [WaterCupsEstimate] BETWEEN 0 AND 24) AND ([RecreationalScreenTimeMinutes] IS NULL OR [RecreationalScreenTimeMinutes] BETWEEN 0 AND 1080) AND ([SocialMediaTimeMinutes] IS NULL OR [SocialMediaTimeMinutes] BETWEEN 0 AND 1080)");
                    table.ForeignKey(
                        name: "FK_DailyTrackings_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ActivityEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DailyTrackingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActivityType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    Intensity = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityEntries", x => x.Id);
                    table.CheckConstraint("CK_ActivityEntries_Duration", "[DurationMinutes] BETWEEN 1 AND 600");
                    table.ForeignKey(
                        name: "FK_ActivityEntries_DailyTrackings_DailyTrackingId",
                        column: x => x.DailyTrackingId,
                        principalTable: "DailyTrackings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DailyHabitEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DailyTrackingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HabitCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IsCompleted = table.Column<bool>(type: "bit", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyHabitEntries", x => x.Id);
                    table.CheckConstraint("CK_DailyHabitEntries_Code", "[HabitCode] IN ('morning_routine','walking','reading','screen_free','relaxation','bedtime_routine')");
                    table.ForeignKey(
                        name: "FK_DailyHabitEntries_DailyTrackings_DailyTrackingId",
                        column: x => x.DailyTrackingId,
                        principalTable: "DailyTrackings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityEntries_DailyTrackingId",
                table: "ActivityEntries",
                column: "DailyTrackingId");

            migrationBuilder.CreateIndex(
                name: "IX_DailyHabitEntries_DailyTrackingId_HabitCode",
                table: "DailyHabitEntries",
                columns: new[] { "DailyTrackingId", "HabitCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyTrackings_UserId_TrackingDate",
                table: "DailyTrackings",
                columns: new[] { "UserId", "TrackingDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActivityEntries");

            migrationBuilder.DropTable(
                name: "DailyHabitEntries");

            migrationBuilder.DropTable(
                name: "DailyTrackings");
        }
    }
}
