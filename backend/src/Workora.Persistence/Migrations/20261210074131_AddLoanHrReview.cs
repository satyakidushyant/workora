using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoanHrReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "hr_note",
                table: "loan_records",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "hr_reviewed_at",
                table: "loan_records",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "hr_reviewed_by_user_id",
                table: "loan_records",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "hr_note",
                table: "loan_records");

            migrationBuilder.DropColumn(
                name: "hr_reviewed_at",
                table: "loan_records");

            migrationBuilder.DropColumn(
                name: "hr_reviewed_by_user_id",
                table: "loan_records");
        }
    }
}
