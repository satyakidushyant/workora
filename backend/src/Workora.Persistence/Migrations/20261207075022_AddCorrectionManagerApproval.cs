using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCorrectionManagerApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "manager_approved_at",
                table: "attendance_corrections",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "manager_employee_id",
                table: "attendance_corrections",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "manager_remarks",
                table: "attendance_corrections",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "manager_approved_at",
                table: "attendance_corrections");

            migrationBuilder.DropColumn(
                name: "manager_employee_id",
                table: "attendance_corrections");

            migrationBuilder.DropColumn(
                name: "manager_remarks",
                table: "attendance_corrections");
        }
    }
}
