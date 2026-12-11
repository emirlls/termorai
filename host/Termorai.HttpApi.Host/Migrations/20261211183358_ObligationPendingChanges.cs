using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Termorai.Migrations
{
    /// <inheritdoc />
    public partial class ObligationPendingChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "declined_change_kind",
                schema: "termorai",
                table: "obligations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "declined_scheduled_date",
                schema: "termorai",
                table: "obligations",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "pending_change_detected_at",
                schema: "termorai",
                table: "obligations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pending_change_kind",
                schema: "termorai",
                table: "obligations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "pending_scheduled_date",
                schema: "termorai",
                table: "obligations",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "declined_change_kind",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "declined_scheduled_date",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "pending_change_detected_at",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "pending_change_kind",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "pending_scheduled_date",
                schema: "termorai",
                table: "obligations");
        }
    }
}
