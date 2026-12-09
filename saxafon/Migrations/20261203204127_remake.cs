using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace saxafon.Migrations
{
    /// <inheritdoc />
    public partial class remake : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "email_notifications_enabled",
                table: "Users",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "reservation_reminders_enabled",
                table: "Users",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "theme",
                table: "Users",
                type: "varchar(25)",
                maxLength: 25,
                nullable: false,
                defaultValue: "SYSTEM");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "email_notifications_enabled",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "reservation_reminders_enabled",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "theme",
                table: "Users");
        }
    }
}
