using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLeaveAccrualAndCarryForward : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "accrual_method",
                table: "leave_types",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "carry_forward_limit",
                table: "leave_types",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "accrued_through_month",
                table: "leave_balances",
                type: "integer",
                nullable: false,
                defaultValue: 12);

            migrationBuilder.AddColumn<decimal>(
                name: "carried_forward_days",
                table: "leave_balances",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "accrual_method",
                table: "leave_types");

            migrationBuilder.DropColumn(
                name: "carry_forward_limit",
                table: "leave_types");

            migrationBuilder.DropColumn(
                name: "accrued_through_month",
                table: "leave_balances");

            migrationBuilder.DropColumn(
                name: "carried_forward_days",
                table: "leave_balances");
        }
    }
}
