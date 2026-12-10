using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace REBOOT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLifestyleCoachConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "LifestyleCoachConsentGranted",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "LifestyleCoachConsentPolicyVersion",
                table: "Users",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LifestyleCoachConsentUpdatedAt",
                table: "Users",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LifestyleCoachConsentGranted",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LifestyleCoachConsentPolicyVersion",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "LifestyleCoachConsentUpdatedAt",
                table: "Users");
        }
    }
}
