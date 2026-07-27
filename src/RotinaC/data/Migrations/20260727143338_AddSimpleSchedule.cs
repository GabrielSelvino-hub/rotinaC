using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RotinaC.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSimpleSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ScheduleDayOfWeek",
                table: "Jobs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ScheduleIntervalDays",
                table: "Jobs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ScheduleStartLocal",
                table: "Jobs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScheduleSummary",
                table: "Jobs",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "ScheduleTime",
                table: "Jobs",
                type: "time",
                nullable: false,
                defaultValue: new TimeSpan(0, 9, 0, 0, 0));

            migrationBuilder.AddColumn<string>(
                name: "ScheduleType",
                table: "Jobs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "weekly");

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "Jobs",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "America/Sao_Paulo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScheduleDayOfWeek",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "ScheduleIntervalDays",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "ScheduleStartLocal",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "ScheduleSummary",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "ScheduleTime",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "ScheduleType",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "Jobs");
        }
    }
}
