using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStatutoryWageFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_esi_wage",
                table: "salary_components",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "is_pf_wage",
                table: "salary_components",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "esi_wages",
                table: "payslips",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "pf_wages",
                table: "payslips",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_esi_wage",
                table: "payheads",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "is_pf_wage",
                table: "payheads",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Earnings already counted towards ESI (gross less reimbursements); PF wages were the basic only.
            migrationBuilder.Sql("UPDATE payheads SET is_esi_wage = true WHERE type = 1 AND category <> 3;");
            migrationBuilder.Sql("UPDATE salary_components SET is_esi_wage = true WHERE type = 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_esi_wage",
                table: "salary_components");

            migrationBuilder.DropColumn(
                name: "is_pf_wage",
                table: "salary_components");

            migrationBuilder.DropColumn(
                name: "esi_wages",
                table: "payslips");

            migrationBuilder.DropColumn(
                name: "pf_wages",
                table: "payslips");

            migrationBuilder.DropColumn(
                name: "is_esi_wage",
                table: "payheads");

            migrationBuilder.DropColumn(
                name: "is_pf_wage",
                table: "payheads");
        }
    }
}
