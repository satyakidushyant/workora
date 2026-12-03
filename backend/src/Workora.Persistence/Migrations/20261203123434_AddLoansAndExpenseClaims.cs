using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoansAndExpenseClaims : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "loan_records",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "expense_claims",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "receipt_content_type",
                table: "expense_claims",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "receipt_file_name",
                table: "expense_claims",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            // Existing loans and claims belong to their employee's company.
            migrationBuilder.Sql("UPDATE loan_records l SET company_id = e.company_id FROM employees e WHERE e.id = l.employee_id;");
            migrationBuilder.Sql("UPDATE expense_claims c SET company_id = e.company_id FROM employees e WHERE e.id = c.employee_id;");

            // Employees and managers no longer see every loan in the company; they use their own pages instead.
            migrationBuilder.Sql("""
                DELETE FROM role_permissions rp
                USING roles r, permissions p
                WHERE rp.role_id = r.id AND rp.permission_id = p.id
                  AND r.is_system_role AND r.name IN ('Employee', 'Manager')
                  AND p.code = 'loans.view';
                DELETE FROM role_permissions rp
                USING roles r, permissions p
                WHERE rp.role_id = r.id AND rp.permission_id = p.id
                  AND r.is_system_role AND r.name = 'Employee'
                  AND p.code = 'expenses.view';
                """);

            migrationBuilder.CreateIndex(
                name: "ix_loan_records_company_id_status",
                table: "loan_records",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_expense_claims_company_id_status",
                table: "expense_claims",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_expense_claims_payroll_run_id",
                table: "expense_claims",
                column: "payroll_run_id");

            migrationBuilder.Sql("ALTER TABLE loan_records ADD CONSTRAINT fk_loan_records_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE expense_claims ADD CONSTRAINT fk_expense_claims_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE loan_records DROP CONSTRAINT IF EXISTS fk_loan_records_company_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE expense_claims DROP CONSTRAINT IF EXISTS fk_expense_claims_company_id_same_tenant;");

            migrationBuilder.DropIndex(
                name: "ix_loan_records_company_id_status",
                table: "loan_records");

            migrationBuilder.DropIndex(
                name: "ix_expense_claims_company_id_status",
                table: "expense_claims");

            migrationBuilder.DropIndex(
                name: "ix_expense_claims_payroll_run_id",
                table: "expense_claims");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "loan_records");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "expense_claims");

            migrationBuilder.DropColumn(
                name: "receipt_content_type",
                table: "expense_claims");

            migrationBuilder.DropColumn(
                name: "receipt_file_name",
                table: "expense_claims");
        }
    }
}
