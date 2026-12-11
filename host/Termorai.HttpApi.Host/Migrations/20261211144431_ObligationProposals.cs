using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Termorai.Migrations
{
    /// <inheritdoc />
    public partial class ObligationProposals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "category",
                schema: "termorai",
                table: "obligations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Other");

            migrationBuilder.AddColumn<string>(
                name: "priority",
                schema: "termorai",
                table: "obligations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Medium");

            migrationBuilder.AddColumn<Guid>(
                name: "proposal_id",
                schema: "termorai",
                table: "obligations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "responsible_party",
                schema: "termorai",
                table: "obligations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Unknown");

            migrationBuilder.AddColumn<Guid>(
                name: "source_chunk_id",
                schema: "termorai",
                table: "obligations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source_clause_number",
                schema: "termorai",
                table: "obligations",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source_excerpt",
                schema: "termorai",
                table: "obligations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "source_page_number",
                schema: "termorai",
                table: "obligations",
                type: "integer",
                nullable: true);

            // Derived obligations: the contract's end is a renewal deadline, the notice deadline a termination one.
            migrationBuilder.Sql("UPDATE termorai.obligations SET category = CASE kind WHEN 'ContractExpiry' THEN 'Renewal' WHEN 'RenewalNoticeDeadline' THEN 'Termination' ELSE 'Other' END, priority = CASE WHEN source = 'Derived' THEN 'High' ELSE 'Medium' END;");

            migrationBuilder.CreateTable(
                name: "obligation_proposals",
                schema: "termorai",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    obligated_party = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    responsible_party = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    priority = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    evidence = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    heading = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    clause_number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    page_number = table.Column<int>(type: "integer", nullable: true),
                    chunk_id = table.Column<Guid>(type: "uuid", nullable: true),
                    quality = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    recurrence = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    anchor = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    offset_value = table.Column<int>(type: "integer", nullable: true),
                    offset_unit = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    fixed_date = table.Column<DateOnly>(type: "date", nullable: true),
                    reference_event = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    rule_text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ambiguities = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    model = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    prompt_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    reviewed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reviewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    review_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    is_carried_over = table.Column<bool>(type: "boolean", nullable: false),
                    obligation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_obligation_proposals", x => x.id);
                    table.ForeignKey(
                        name: "fk_obligation_proposals_contract_documents_document_id",
                        column: x => x.document_id,
                        principalSchema: "termorai",
                        principalTable: "contract_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_obligations_proposal_id",
                schema: "termorai",
                table: "obligations",
                column: "proposal_id");

            migrationBuilder.CreateIndex(
                name: "ix_obligation_proposals_document_id",
                schema: "termorai",
                table: "obligation_proposals",
                column: "document_id");

            migrationBuilder.CreateIndex(
                name: "ix_obligation_proposals_obligation_id",
                schema: "termorai",
                table: "obligation_proposals",
                column: "obligation_id");

            migrationBuilder.CreateIndex(
                name: "ix_obligation_proposals_tenant_id_status",
                schema: "termorai",
                table: "obligation_proposals",
                columns: new[] { "tenant_id", "status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "obligation_proposals",
                schema: "termorai");

            migrationBuilder.DropIndex(
                name: "ix_obligations_proposal_id",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "category",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "priority",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "proposal_id",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "responsible_party",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "source_chunk_id",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "source_clause_number",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "source_excerpt",
                schema: "termorai",
                table: "obligations");

            migrationBuilder.DropColumn(
                name: "source_page_number",
                schema: "termorai",
                table: "obligations");
        }
    }
}
