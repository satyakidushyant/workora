using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TaxDeclarationEarlierPay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "previous_employer_income",
                table: "tax_declarations",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "previous_employer_tax",
                table: "tax_declarations",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "rent_city",
                table: "tax_declarations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "non_taxable_pay",
                table: "payslips",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            // Months already paid in the tax year 2026-27 count their not-taxable pay too, so the months left correct the tax.
            // HRA and LTA stay in: see IncomeTax.IsLeftOut. Earlier years keep the Form 16 they had.
            migrationBuilder.Sql("""
                UPDATE payslips p SET non_taxable_pay = x.amount
                FROM (
                    SELECT i.payslip_id, sum(i.amount) AS amount
                    FROM payslip_items i
                    JOIN payslips s ON s.id = i.payslip_id
                    JOIN payroll_runs r ON r.id = s.payroll_run_id
                    CROSS JOIN LATERAL (
                        SELECT a.salary_structure_id FROM employee_salary_assignments a
                        WHERE a.employee_id = s.employee_id AND NOT a.is_deleted
                            AND a.effective_from < make_date(r.period_year, r.period_month, 1) + interval '1 month'
                            AND (a.effective_to IS NULL OR a.effective_to >= make_date(r.period_year, r.period_month, 1))
                        ORDER BY a.effective_from DESC LIMIT 1) a
                    WHERE r.run_type = 1 AND r.period_year * 12 + r.period_month >= 2026 * 12 + 4
                        AND i.type = 1 AND upper(i.component_code) NOT IN ('BASIC', 'HRA', 'LTA')
                        AND EXISTS (SELECT 1 FROM salary_components c WHERE c.salary_structure_id = a.salary_structure_id
                            AND c.type = 1 AND NOT c.is_taxable AND upper(c.code) = upper(i.component_code))
                    GROUP BY i.payslip_id) x
                WHERE x.payslip_id = p.id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "previous_employer_income",
                table: "tax_declarations");

            migrationBuilder.DropColumn(
                name: "previous_employer_tax",
                table: "tax_declarations");

            migrationBuilder.DropColumn(
                name: "rent_city",
                table: "tax_declarations");

            migrationBuilder.DropColumn(
                name: "non_taxable_pay",
                table: "payslips");
        }
    }
}
