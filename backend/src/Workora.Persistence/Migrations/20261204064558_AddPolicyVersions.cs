using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPolicyVersions : Migration
    {
        // Same-tenant composite FKs (MT-D-03); the principals need a (tenant_id, id) key.
        private static readonly string[] TenantKeyPrincipals = { "policies", "policy_versions" };

        private static readonly (string Table, string Column, string Principal)[] SameTenantKeys =
        {
            ("policies", "company_id", "companies"),
            ("policy_versions", "company_id", "companies"),
            ("policy_versions", "policy_id", "policies"),
            ("policy_acknowledgments", "company_id", "companies"),
            ("policy_acknowledgments", "policy_id", "policies"),
            ("policy_acknowledgments", "policy_version_id", "policy_versions"),
            ("policy_acknowledgments", "employee_id", "employees"),
        };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_policy_acknowledgments_employees_employee_id",
                table: "policy_acknowledgments");

            migrationBuilder.DropIndex(
                name: "ix_policy_acknowledgments_policy_id_employee_id",
                table: "policy_acknowledgments");

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "policy_acknowledgments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "policy_version_id",
                table: "policy_acknowledgments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "category",
                table: "policies",
                type: "integer",
                nullable: false,
                defaultValue: 8);

            migrationBuilder.AddColumn<int>(
                name: "current_version_number",
                table: "policies",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "status",
                table: "policies",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "summary",
                table: "policies",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "policy_versions",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    policy_id = table.Column<int>(type: "integer", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    is_published = table.Column<bool>(type: "boolean", nullable: false),
                    content = table.Column<string>(type: "text", nullable: true),
                    file_key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    file_size_bytes = table.Column<long>(type: "bigint", nullable: true),
                    change_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    effective_date = table.Column<DateOnly>(type: "date", nullable: false),
                    published_by_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_policy_versions", x => x.id);
                    table.ForeignKey(
                        name: "fk_policy_versions_policies_policy_id",
                        column: x => x.policy_id,
                        principalTable: "policies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Each existing policy becomes a published policy whose text is version 1; its acknowledgments belong to that version.
            migrationBuilder.Sql(@"
INSERT INTO policy_versions (company_id, policy_id, number, is_published, content, change_note, effective_date, published_at, uuid, is_active, tenant_id)
SELECT company_id, id, 1, TRUE, NULLIF(BTRIM(content), ''),
       CASE WHEN BTRIM(COALESCE(version, '')) <> '' THEN 'Imported as version ' || BTRIM(version) END,
       effective_date, created_at, gen_random_uuid(), TRUE, tenant_id
FROM policies;
UPDATE policies SET status = 2, current_version_number = 1, category = 8;
UPDATE policy_acknowledgments a SET company_id = p.company_id, policy_version_id = v.id
FROM policies p JOIN policy_versions v ON v.policy_id = p.id AND v.number = 1
WHERE a.policy_id = p.id;");

            migrationBuilder.DropColumn(
                name: "content",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "effective_date",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "version",
                table: "policies");

            migrationBuilder.CreateIndex(
                name: "ix_policy_acknowledgments_policy_id_employee_id",
                table: "policy_acknowledgments",
                columns: new[] { "policy_id", "employee_id" });

            migrationBuilder.CreateIndex(
                name: "ix_policy_acknowledgments_policy_version_id_employee_id",
                table: "policy_acknowledgments",
                columns: new[] { "policy_version_id", "employee_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_policies_company_id_status",
                table: "policies",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_policy_versions_policy_id_number",
                table: "policy_versions",
                columns: new[] { "policy_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_policy_versions_tenant_id",
                table: "policy_versions",
                column: "tenant_id");

            migrationBuilder.AddForeignKey(
                name: "fk_policy_acknowledgments_employees_employee_id",
                table: "policy_acknowledgments",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_policy_acknowledgments_policy_versions_policy_version_id",
                table: "policy_acknowledgments",
                column: "policy_version_id",
                principalTable: "policy_versions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            foreach (var table in TenantKeyPrincipals)
            {
                migrationBuilder.Sql($"ALTER TABLE {table} ADD CONSTRAINT ak_{table}_tenant_id_id UNIQUE (tenant_id, id);");
            }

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

            foreach (var table in TenantKeyPrincipals)
            {
                migrationBuilder.Sql($"ALTER TABLE {table} DROP CONSTRAINT IF EXISTS ak_{table}_tenant_id_id;");
            }

            migrationBuilder.DropForeignKey(
                name: "fk_policy_acknowledgments_employees_employee_id",
                table: "policy_acknowledgments");

            migrationBuilder.DropForeignKey(
                name: "fk_policy_acknowledgments_policy_versions_policy_version_id",
                table: "policy_acknowledgments");

            migrationBuilder.AddColumn<string>(
                name: "content",
                table: "policies",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "effective_date",
                table: "policies",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<string>(
                name: "version",
                table: "policies",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            // A policy keeps the text of its version in force (or of its first draft); an employee keeps one acknowledgment per policy.
            migrationBuilder.Sql(@"
UPDATE policies p SET content = COALESCE(v.content, ''), effective_date = v.effective_date, version = v.number || '.0'
FROM policy_versions v
WHERE v.policy_id = p.id AND v.number = GREATEST(p.current_version_number, 1);
DELETE FROM policy_acknowledgments a USING policy_acknowledgments b
WHERE a.policy_id = b.policy_id AND a.employee_id = b.employee_id AND a.id < b.id;");

            migrationBuilder.DropTable(
                name: "policy_versions");

            migrationBuilder.DropIndex(
                name: "ix_policy_acknowledgments_policy_id_employee_id",
                table: "policy_acknowledgments");

            migrationBuilder.DropIndex(
                name: "ix_policy_acknowledgments_policy_version_id_employee_id",
                table: "policy_acknowledgments");

            migrationBuilder.DropIndex(
                name: "ix_policies_company_id_status",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "policy_acknowledgments");

            migrationBuilder.DropColumn(
                name: "policy_version_id",
                table: "policy_acknowledgments");

            migrationBuilder.DropColumn(
                name: "category",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "current_version_number",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "status",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "summary",
                table: "policies");

            migrationBuilder.CreateIndex(
                name: "ix_policy_acknowledgments_policy_id_employee_id",
                table: "policy_acknowledgments",
                columns: new[] { "policy_id", "employee_id" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_policy_acknowledgments_employees_employee_id",
                table: "policy_acknowledgments",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
