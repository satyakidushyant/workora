using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MakeFinancialYearsCompanyScoped : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "financial_years",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Years were kept per organization. Each company now gets its own copy: the first company keeps the rows, every other
            // company gets copies. Rows of an organization with no company cannot belong anywhere and are removed.
            migrationBuilder.Sql("DELETE FROM financial_years f WHERE NOT EXISTS (SELECT 1 FROM companies c WHERE c.tenant_id = f.tenant_id);");
            migrationBuilder.Sql(@"INSERT INTO financial_years (tenant_id, company_id, name, start_date, end_date, is_current, is_closed, is_active, uuid,
    created_at, created_by, updated_at, updated_by, is_deleted, deleted_at, deleted_by)
SELECT f.tenant_id, c.id, f.name, f.start_date, f.end_date, f.is_current, f.is_closed, f.is_active, gen_random_uuid(),
    f.created_at, f.created_by, f.updated_at, f.updated_by, f.is_deleted, f.deleted_at, f.deleted_by
FROM financial_years f
JOIN companies c ON c.tenant_id = f.tenant_id AND c.is_deleted = false
WHERE f.company_id = 0
  AND c.id <> (SELECT c2.id FROM companies c2 WHERE c2.tenant_id = f.tenant_id ORDER BY c2.is_deleted, c2.id LIMIT 1);");
            migrationBuilder.Sql(@"UPDATE financial_years f
SET company_id = (SELECT c.id FROM companies c WHERE c.tenant_id = f.tenant_id ORDER BY c.is_deleted, c.id LIMIT 1)
WHERE company_id = 0;");

            // One current year per company (the latest), and names unique within a company.
            migrationBuilder.Sql(@"UPDATE financial_years f SET is_current = false
WHERE is_current AND is_deleted = false AND EXISTS (SELECT 1 FROM financial_years g WHERE g.company_id = f.company_id AND g.is_current
    AND g.is_deleted = false AND (g.start_date, g.id) > (f.start_date, f.id));");
            migrationBuilder.Sql(@"UPDATE financial_years f SET name = left(f.name, 38) || ' #' || f.id
WHERE is_deleted = false AND EXISTS (SELECT 1 FROM financial_years g WHERE g.company_id = f.company_id AND g.is_deleted = false
    AND lower(g.name) = lower(f.name) AND g.id < f.id);");
            migrationBuilder.Sql("UPDATE financial_years SET is_current = false WHERE is_closed;");

            migrationBuilder.Sql("ALTER TABLE financial_years ADD CONSTRAINT fk_financial_years_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");

            migrationBuilder.CreateIndex(
                name: "ix_financial_years_company_id_current",
                table: "financial_years",
                column: "company_id",
                unique: true,
                filter: "is_current = true AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_financial_years_company_id_name",
                table: "financial_years",
                columns: new[] { "company_id", "name" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_financial_years_company_id_start_date",
                table: "financial_years",
                columns: new[] { "company_id", "start_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE financial_years DROP CONSTRAINT IF EXISTS fk_financial_years_company_id_same_tenant;");

            migrationBuilder.DropIndex(
                name: "ix_financial_years_company_id_current",
                table: "financial_years");

            migrationBuilder.DropIndex(
                name: "ix_financial_years_company_id_name",
                table: "financial_years");

            migrationBuilder.DropIndex(
                name: "ix_financial_years_company_id_start_date",
                table: "financial_years");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "financial_years");
        }
    }
}
