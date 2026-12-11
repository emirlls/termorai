using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Termorai.Migrations
{
    /// <inheritdoc />
    public partial class Obligations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "obligations",
                schema: "termorai",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_version_id = table.Column<Guid>(type: "uuid", nullable: true),
                    kind = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    source = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    recurrence = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    reminder_days_before = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    assignee_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_field_keys = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    is_human_verified = table.Column<bool>(type: "boolean", nullable: false),
                    completed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    completion_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    reminded_for_due_date = table.Column<DateOnly>(type: "date", nullable: true),
                    overdue_notified_for_due_date = table.Column<DateOnly>(type: "date", nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    last_modification_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_obligations", x => x.id);
                    table.ForeignKey(
                        name: "fk_obligations_contract_documents_document_id",
                        column: x => x.document_id,
                        principalSchema: "termorai",
                        principalTable: "contract_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_obligations_document_id",
                schema: "termorai",
                table: "obligations",
                column: "document_id");

            migrationBuilder.CreateIndex(
                name: "ix_obligations_tenant_id_assignee_user_id_status",
                schema: "termorai",
                table: "obligations",
                columns: new[] { "tenant_id", "assignee_user_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_obligations_tenant_id_status_due_date",
                schema: "termorai",
                table: "obligations",
                columns: new[] { "tenant_id", "status", "due_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "obligations",
                schema: "termorai");
        }
    }
}
