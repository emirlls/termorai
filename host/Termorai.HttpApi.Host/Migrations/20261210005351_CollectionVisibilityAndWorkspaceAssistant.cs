using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Termorai.Migrations
{
    /// <inheritdoc />
    public partial class CollectionVisibilityAndWorkspaceAssistant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "index_only",
                schema: "termorai",
                table: "document_processing_runs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<Guid>(
                name: "collection_id",
                schema: "termorai",
                table: "conversations",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "kind",
                schema: "termorai",
                table: "collections",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Contracts");

            migrationBuilder.AddColumn<string>(
                name: "visibility",
                schema: "termorai",
                table: "collections",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Restricted");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "index_only",
                schema: "termorai",
                table: "document_processing_runs");

            migrationBuilder.DropColumn(
                name: "kind",
                schema: "termorai",
                table: "collections");

            migrationBuilder.DropColumn(
                name: "visibility",
                schema: "termorai",
                table: "collections");

            // Workspace threads have no collection and cannot exist in the old schema; messages and citations cascade.
            migrationBuilder.Sql("DELETE FROM termorai.conversations WHERE collection_id IS NULL;");

            migrationBuilder.AlterColumn<Guid>(
                name: "collection_id",
                schema: "termorai",
                table: "conversations",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
