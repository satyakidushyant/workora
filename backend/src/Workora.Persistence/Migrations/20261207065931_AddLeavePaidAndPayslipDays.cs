using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLeavePaidAndPayslipDays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "lop_days",
                table: "payslips",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "paid_days",
                table: "payslips",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_paid",
                table: "leave_types",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            // Loss-of-pay leave types already in use are unpaid.
            migrationBuilder.Sql("UPDATE leave_types SET is_paid = false WHERE upper(code) IN ('LOP', 'LWP');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "lop_days",
                table: "payslips");

            migrationBuilder.DropColumn(
                name: "paid_days",
                table: "payslips");

            migrationBuilder.DropColumn(
                name: "is_paid",
                table: "leave_types");
        }
    }
}
