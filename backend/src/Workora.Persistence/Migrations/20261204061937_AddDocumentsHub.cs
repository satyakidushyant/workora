using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentsHub : Migration
    {
        private static readonly (string Table, string Column, string Principal)[] SameTenantKeys =
        {
            ("documents", "company_id", "companies"),
            ("documents", "employee_id", "employees"),
        };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_documents_employees_employee_id",
                table: "documents");

            migrationBuilder.RenameColumn(
                name: "file_path",
                table: "documents",
                newName: "file_key");

            migrationBuilder.AddColumn<DateOnly>(
                name: "expiry_date",
                table: "documents",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_shared",
                table: "documents",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "issue_date",
                table: "documents",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "reject_reason",
                table: "documents",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "reviewed_at",
                table: "documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "reviewed_by_name",
                table: "documents",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "status",
                table: "documents",
                type: "integer",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "uploaded_at",
                table: "documents",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "uploaded_by_name",
                table: "documents",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_documents_company_id_employee_id",
                table: "documents",
                columns: new[] { "company_id", "employee_id" });

            migrationBuilder.CreateIndex(
                name: "ix_documents_company_id_expiry_date",
                table: "documents",
                columns: new[] { "company_id", "expiry_date" });

            migrationBuilder.AddForeignKey(
                name: "fk_documents_employees_employee_id",
                table: "documents",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Existing documents were uploaded by HR: verified, uploaded when created. The old categories
            // (employee record, company policy, financial, training material, general) have no match in the new list.
            migrationBuilder.Sql("UPDATE documents SET uploaded_at = created_at, category = 13;");

            // MT-DB-03: same-tenant composite foreign keys (companies and employees already have their (tenant_id, id) keys).
            foreach (var (table, column, principal) in SameTenantKeys)
            {
                migrationBuilder.Sql($"ALTER TABLE {table} ADD CONSTRAINT fk_{table}_{column}_same_tenant " +
                    $"FOREIGN KEY (tenant_id, {column}) REFERENCES {principal} (tenant_id, id);");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (table, column, _) in SameTenantKeys)
            {
                migrationBuilder.Sql($"ALTER TABLE {table} DROP CONSTRAINT IF EXISTS fk_{table}_{column}_same_tenant;");
            }

            // Every new category becomes the old "general".
            migrationBuilder.Sql("UPDATE documents SET category = 5;");

            migrationBuilder.DropForeignKey(
                name: "fk_documents_employees_employee_id",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "ix_documents_company_id_employee_id",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "ix_documents_company_id_expiry_date",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "expiry_date",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "is_shared",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "issue_date",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "reject_reason",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "reviewed_by_name",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "status",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "uploaded_at",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "uploaded_by_name",
                table: "documents");

            migrationBuilder.RenameColumn(
                name: "file_key",
                table: "documents",
                newName: "file_path");

            migrationBuilder.AddForeignKey(
                name: "fk_documents_employees_employee_id",
                table: "documents",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
