using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOffCyclePayrollRuns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_payroll_runs_company_id_period_month_period_year",
                table: "payroll_runs");

            migrationBuilder.AddColumn<string>(
                name: "reason",
                table: "payroll_runs",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "run_type",
                table: "payroll_runs",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "ix_payroll_runs_company_id_period_month_period_year",
                table: "payroll_runs",
                columns: new[] { "company_id", "period_month", "period_year" },
                unique: true,
                filter: "run_type = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_payroll_runs_company_id_period_month_period_year",
                table: "payroll_runs");

            migrationBuilder.DropColumn(
                name: "reason",
                table: "payroll_runs");

            migrationBuilder.DropColumn(
                name: "run_type",
                table: "payroll_runs");

            migrationBuilder.CreateIndex(
                name: "ix_payroll_runs_company_id_period_month_period_year",
                table: "payroll_runs",
                columns: new[] { "company_id", "period_month", "period_year" },
                unique: true);
        }
    }
}
