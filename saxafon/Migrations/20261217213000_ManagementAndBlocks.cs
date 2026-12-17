using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace saxafon.Migrations
{
    /// <inheritdoc />
    public partial class ManagementAndBlocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "booking_banned_until",
                table: "Users",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "booking_ban_reason",
                table: "Users",
                type: "varchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "assigned_professor_id",
                table: "Resources",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ResourceBlocks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ResourceId = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    start_time = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    end_time = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    reason = table.Column<string>(type: "varchar(300)", maxLength: 300, nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResourceBlocks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResourceBlocks_Resources_ResourceId",
                        column: x => x.ResourceId,
                        principalTable: "Resources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ResourceBlocks_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Resources_assigned_professor_id",
                table: "Resources",
                column: "assigned_professor_id");

            migrationBuilder.CreateIndex(
                name: "IX_ResourceBlocks_CreatedByUserId",
                table: "ResourceBlocks",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ResourceBlocks_ResourceId_start_time_end_time",
                table: "ResourceBlocks",
                columns: new[] { "ResourceId", "start_time", "end_time" });

            migrationBuilder.AddForeignKey(
                name: "FK_Resources_Users_assigned_professor_id",
                table: "Resources",
                column: "assigned_professor_id",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Resources_Users_assigned_professor_id",
                table: "Resources");

            migrationBuilder.DropTable(
                name: "ResourceBlocks");

            migrationBuilder.DropIndex(
                name: "IX_Resources_assigned_professor_id",
                table: "Resources");

            migrationBuilder.DropColumn(
                name: "assigned_professor_id",
                table: "Resources");

            migrationBuilder.DropColumn(
                name: "booking_ban_reason",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "booking_banned_until",
                table: "Users");
        }
    }
}
