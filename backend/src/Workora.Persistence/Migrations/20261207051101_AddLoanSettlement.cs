using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoanSettlement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "closed_by_user_id",
                table: "loan_records",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "closed_on",
                table: "loan_records",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "closure_kind",
                table: "loan_records",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "closure_note",
                table: "loan_records",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "settled_amount",
                table: "loan_records",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateOnly>(
                name: "settled_on",
                table: "loan_emi_schedules",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "closed_by_user_id",
                table: "loan_records");

            migrationBuilder.DropColumn(
                name: "closed_on",
                table: "loan_records");

            migrationBuilder.DropColumn(
                name: "closure_kind",
                table: "loan_records");

            migrationBuilder.DropColumn(
                name: "closure_note",
                table: "loan_records");

            migrationBuilder.DropColumn(
                name: "settled_amount",
                table: "loan_records");

            migrationBuilder.DropColumn(
                name: "settled_on",
                table: "loan_emi_schedules");
        }
    }
}
