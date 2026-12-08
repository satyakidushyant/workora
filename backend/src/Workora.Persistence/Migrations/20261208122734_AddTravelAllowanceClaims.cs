using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTravelAllowanceClaims : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "travel_km",
                table: "expense_claims",
                type: "numeric(10,1)",
                precision: 10,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "travel_month",
                table: "expense_claims",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "travel_rate_per_km",
                table: "expense_claims",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_expense_claims_employee_travel_month",
                table: "expense_claims",
                columns: new[] { "employee_id", "travel_month" },
                unique: true,
                filter: "travel_month IS NOT NULL AND status <> 5");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_expense_claims_employee_travel_month",
                table: "expense_claims");

            migrationBuilder.DropColumn(
                name: "travel_km",
                table: "expense_claims");

            migrationBuilder.DropColumn(
                name: "travel_month",
                table: "expense_claims");

            migrationBuilder.DropColumn(
                name: "travel_rate_per_km",
                table: "expense_claims");
        }
    }
}
