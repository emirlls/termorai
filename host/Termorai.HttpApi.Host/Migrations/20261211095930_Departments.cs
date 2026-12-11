using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Termorai.Migrations
{
    /// <inheritdoc />
    public partial class Departments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "department_id",
                schema: "termorai",
                table: "workspace_memberships",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "department_id",
                schema: "termorai",
                table: "contract_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "departments",
                schema: "termorai",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    extra_properties = table.Column<string>(type: "text", nullable: false),
                    concurrency_stamp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    creation_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    creator_id = table.Column<Guid>(type: "uuid", nullable: true),
                    last_modification_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_modifier_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_departments", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_workspace_memberships_department_id",
                schema: "termorai",
                table: "workspace_memberships",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "ix_contract_documents_department_id",
                schema: "termorai",
                table: "contract_documents",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "ix_departments_tenant_id_name",
                schema: "termorai",
                table: "departments",
                columns: new[] { "tenant_id", "name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_contract_documents_departments_department_id",
                schema: "termorai",
                table: "contract_documents",
                column: "department_id",
                principalSchema: "termorai",
                principalTable: "departments",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_workspace_memberships_departments_department_id",
                schema: "termorai",
                table: "workspace_memberships",
                column: "department_id",
                principalSchema: "termorai",
                principalTable: "departments",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_contract_documents_departments_department_id",
                schema: "termorai",
                table: "contract_documents");

            migrationBuilder.DropForeignKey(
                name: "fk_workspace_memberships_departments_department_id",
                schema: "termorai",
                table: "workspace_memberships");

            migrationBuilder.DropTable(
                name: "departments",
                schema: "termorai");

            migrationBuilder.DropIndex(
                name: "ix_workspace_memberships_department_id",
                schema: "termorai",
                table: "workspace_memberships");

            migrationBuilder.DropIndex(
                name: "ix_contract_documents_department_id",
                schema: "termorai",
                table: "contract_documents");

            migrationBuilder.DropColumn(
                name: "department_id",
                schema: "termorai",
                table: "workspace_memberships");

            migrationBuilder.DropColumn(
                name: "department_id",
                schema: "termorai",
                table: "contract_documents");
        }
    }
}
