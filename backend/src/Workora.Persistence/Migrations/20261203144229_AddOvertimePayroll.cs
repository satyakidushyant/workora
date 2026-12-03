using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOvertimePayroll : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_overtime_requests_status",
                table: "overtime_requests");

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "overtime_requests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "paid_amount",
                table: "overtime_requests",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "review_comments",
                table: "overtime_requests",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "reviewed_at",
                table: "overtime_requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "reviewed_by_user_id",
                table: "overtime_requests",
                type: "integer",
                nullable: true);

            // Existing requests belong to their employee's company; the second approval stage is gone.
            migrationBuilder.Sql("UPDATE overtime_requests o SET company_id = e.company_id FROM employees e WHERE e.id = o.employee_id;");
            migrationBuilder.Sql("UPDATE overtime_requests SET status = 1 WHERE status = 2;");

            migrationBuilder.CreateIndex(
                name: "ix_overtime_requests_company_id_status",
                table: "overtime_requests",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_overtime_requests_payroll_run_id",
                table: "overtime_requests",
                column: "payroll_run_id");

            migrationBuilder.Sql("ALTER TABLE overtime_requests ADD CONSTRAINT fk_overtime_requests_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE overtime_requests DROP CONSTRAINT IF EXISTS fk_overtime_requests_company_id_same_tenant;");

            migrationBuilder.DropIndex(
                name: "ix_overtime_requests_company_id_status",
                table: "overtime_requests");

            migrationBuilder.DropIndex(
                name: "ix_overtime_requests_payroll_run_id",
                table: "overtime_requests");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "overtime_requests");

            migrationBuilder.DropColumn(
                name: "paid_amount",
                table: "overtime_requests");

            migrationBuilder.DropColumn(
                name: "review_comments",
                table: "overtime_requests");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                table: "overtime_requests");

            migrationBuilder.DropColumn(
                name: "reviewed_by_user_id",
                table: "overtime_requests");

            migrationBuilder.CreateIndex(
                name: "ix_overtime_requests_status",
                table: "overtime_requests",
                column: "status");
        }
    }
}
