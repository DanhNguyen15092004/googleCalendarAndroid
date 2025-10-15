using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScheduleNotesApi.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduleConfigToUserPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "default_duration_weeks",
                table: "user_preferences",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "default_schedule_days",
                table: "user_preferences",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "default_duration_weeks",
                table: "user_preferences");

            migrationBuilder.DropColumn(
                name: "default_schedule_days",
                table: "user_preferences");
        }
    }
}
