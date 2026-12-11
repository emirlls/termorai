using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Termorai.Migrations
{
    /// <inheritdoc />
    public partial class ObligationSchedulesEvidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "anchor",
                schema: "termorai",
                table: "obligations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "FixedDate");

            migrationBuilder.AddColumn<string>(
                name: "business_day_rule",
                schema: "termorai",
                table: "obligations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "None");

            migrationBuilder.AddColumn<string>(
                name: "offset_unit",
                schema: "termorai",
                table: "obligations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Days");

            migrationBuilder.AddColumn<int>(
                name: "offset_value",
                schema: "termorai",
                table: "obligations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateOnly>(
                name: "scheduled_date",
                schema: "termorai",
                table: "obligations",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.CreateTable(
                name: "holidays",
                schema: "termorai",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_holidays", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "obligation_assignees",
                schema: "termorai",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    obligation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_obligation_assignees", x => x.id);
                    table.ForeignKey(
                        name: "fk_obligation_assignees_obligations_obligation_id",
                        column: x => x.obligation_id,
                        principalSchema: "termorai",
                        principalTable: "obligations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "obligation_evidence",
                schema: "termorai",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    obligation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    size = table.Column<long>(type: "bigint", nullable: false),
                    blob_name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    uploaded_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_obligation_evidence", x => x.id);
                    table.ForeignKey(
                        name: "fk_obligation_evidence_obligations_obligation_id",
                        column: x => x.obligation_id,
                        principalSchema: "termorai",
                        principalTable: "obligations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_holidays_tenant_id_date",
                schema: "termorai",
                table: "holidays",
                columns: new[] { "tenant_id", "date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_obligation_assignees_obligation_id_user_id",
                schema: "termorai",
                table: "obligation_assignees",
                columns: new[] { "obligation_id", "user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_obligation_assignees_user_id",
                schema: "termorai",
                table: "obligation_assignees",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_obligation_evidence_document_id",
                schema: "termorai",
                table: "obligation_evidence",
                column: "document_id");

            migrationBuilder.CreateIndex(
                name: "ix_obligation_evidence_obligation_id",
                schema: "termorai",
                table: "obligation_evidence",
                column: "obligation_id");

            // Existing obligations keep their date as the scheduled one, and their single assignee moves to the new table.
            migrationBuilder.Sql("UPDATE termorai.obligations SET scheduled_date = due_date;");
            migrationBuilder.Sql(
                "INSERT INTO termorai.obligation_assignees (obligation_id, user_id) " +
                "SELECT id, assignee_user_id FROM termorai.obligations WHERE assignee_user_id IS NOT NULL;");

            migrationBuilder.DropIndex(
                name: "ix_obligations_tenant_id_assignee_user_id_status",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "assignee_user_id",
                schema: "termorai",
                table: "obligations");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "holidays",
                schema: "termorai");

            migrationBuilder.DropTable(
                name: "obligation_assignees",
                schema: "termorai");

            migrationBuilder.DropTable(
                name: "obligation_evidence",
                schema: "termorai");

            migrationBuilder.DropColumn(
                name: "anchor",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "business_day_rule",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "offset_unit",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "offset_value",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "scheduled_date",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.AddColumn<Guid>(
                name: "assignee_user_id",
                schema: "termorai",
                table: "obligations",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_obligations_tenant_id_assignee_user_id_status",
                schema: "termorai",
                table: "obligations",
                columns: new[] { "tenant_id", "assignee_user_id", "status" });
        }
    }
}
