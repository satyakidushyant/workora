using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollRunBranch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_payroll_runs_company_id_period_month_period_year",
                table: "payroll_runs");

            migrationBuilder.AddColumn<int>(
                name: "branch_id",
                table: "payroll_runs",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_payroll_runs_branch_id",
                table: "payroll_runs",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_payroll_runs_company_id_period_year_period_month",
                table: "payroll_runs",
                columns: new[] { "company_id", "period_year", "period_month" },
                unique: true,
                filter: "run_type = 1 AND status <> 5 AND branch_id IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_payroll_runs_company_id_period_year_period_month_branch_id",
                table: "payroll_runs",
                columns: new[] { "company_id", "period_year", "period_month", "branch_id" },
                unique: true,
                filter: "run_type = 1 AND status <> 5 AND branch_id IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "fk_payroll_runs_branches_branch_id",
                table: "payroll_runs",
                column: "branch_id",
                principalTable: "branches",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // FR-28.1: a run's branch is a branch of the run's own company (and so of its tenant), and only regular runs are made per
            // branch; off-cycle adjustment runs stay company-wide. Composite keys let the database refuse another company's branch.
            migrationBuilder.Sql("ALTER TABLE branches ADD CONSTRAINT ak_branches_company_id_id UNIQUE (company_id, id);");
            migrationBuilder.Sql("ALTER TABLE payroll_runs ADD CONSTRAINT fk_payroll_runs_branch_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, branch_id) REFERENCES branches (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE payroll_runs ADD CONSTRAINT fk_payroll_runs_branch_id_same_company " +
                                 "FOREIGN KEY (company_id, branch_id) REFERENCES branches (company_id, id);");
            migrationBuilder.Sql("ALTER TABLE payroll_runs ADD CONSTRAINT ck_payroll_runs_branch_regular_only " +
                                 "CHECK (branch_id IS NULL OR run_type = 1);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The old rule (one regular run per company and month) cannot hold once a month was run branch by branch: refuse rather
            // than lose payroll. Cancel the branch runs and remove them first.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM payroll_runs WHERE branch_id IS NOT NULL) THEN
                        RAISE EXCEPTION 'AddPayrollRunBranch cannot be reverted: payroll_runs has runs made per branch.';
                    END IF;
                END $$;
                """);
            foreach (var (table, constraint) in new[]
            {
                ("payroll_runs", "ck_payroll_runs_branch_regular_only"),
                ("payroll_runs", "fk_payroll_runs_branch_id_same_company"),
                ("payroll_runs", "fk_payroll_runs_branch_id_same_tenant"),
                ("branches", "ak_branches_company_id_id")
            })
            {
                migrationBuilder.Sql($"ALTER TABLE {table} DROP CONSTRAINT IF EXISTS {constraint};");
            }

            migrationBuilder.DropForeignKey(
                name: "fk_payroll_runs_branches_branch_id",
                table: "payroll_runs");

            migrationBuilder.DropIndex(
                name: "ix_payroll_runs_branch_id",
                table: "payroll_runs");

            migrationBuilder.DropIndex(
                name: "ix_payroll_runs_company_id_period_year_period_month",
                table: "payroll_runs");

            migrationBuilder.DropIndex(
                name: "ix_payroll_runs_company_id_period_year_period_month_branch_id",
                table: "payroll_runs");

            migrationBuilder.DropColumn(
                name: "branch_id",
                table: "payroll_runs");

            migrationBuilder.CreateIndex(
                name: "ix_payroll_runs_company_id_period_month_period_year",
                table: "payroll_runs",
                columns: new[] { "company_id", "period_month", "period_year" },
                unique: true,
                filter: "run_type = 1");
        }
    }
}
