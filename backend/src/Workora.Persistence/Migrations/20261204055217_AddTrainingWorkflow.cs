using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTrainingWorkflow : Migration
    {
        private static readonly (string Table, string Column, string Principal)[] SameTenantKeys =
        {
            ("training_programs", "company_id", "companies"),
            ("training_enrollments", "company_id", "companies"),
            ("training_enrollments", "employee_id", "employees"),
            ("training_enrollments", "training_program_id", "training_programs"),
        };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE training_enrollments SET status = CASE status WHEN 2 THEN 1 WHEN 3 THEN 2 ELSE status END;");

            migrationBuilder.DropForeignKey(
                name: "fk_training_enrollments_employees_employee_id",
                table: "training_enrollments");

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "training_programs",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AlterColumn<int>(
                name: "capacity",
                table: "training_programs",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<bool>(
                name: "allow_self_enrol",
                table: "training_programs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "cancel_reason",
                table: "training_programs",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "category",
                table: "training_programs",
                type: "integer",
                nullable: false,
                defaultValue: 7);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "completed_at",
                table: "training_programs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "location",
                table: "training_programs",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "mode",
                table: "training_programs",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "status",
                table: "training_programs",
                type: "integer",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "training_enrollments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "enrolled_at",
                table: "training_enrollments",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "feedback",
                table: "training_enrollments",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "feedback_at",
                table: "training_enrollments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "nominated_by_name",
                table: "training_enrollments",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "rating",
                table: "training_enrollments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "score",
                table: "training_enrollments",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_training_programs_company_id_status_start_date",
                table: "training_programs",
                columns: new[] { "company_id", "status", "start_date" });

            migrationBuilder.CreateIndex(
                name: "ix_training_enrollments_company_id_employee_id",
                table: "training_enrollments",
                columns: new[] { "company_id", "employee_id" });

            migrationBuilder.AddForeignKey(
                name: "fk_training_enrollments_employees_employee_id",
                table: "training_enrollments",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Existing rows: enrolments take their program's company and the program's creation time; programs that
            // have ended count as held.
            migrationBuilder.Sql("""
                UPDATE training_enrollments e
                SET company_id = p.company_id, enrolled_at = p.created_at
                FROM training_programs p
                WHERE p.id = e.training_program_id;
                """);
            migrationBuilder.Sql("UPDATE training_programs SET status = 3, completed_at = end_date::timestamptz WHERE end_date < CURRENT_DATE;");

            // MT-DB-03: same-tenant composite foreign keys.
            migrationBuilder.Sql("ALTER TABLE training_programs ADD CONSTRAINT ak_training_programs_tenant_id_id UNIQUE (tenant_id, id);");
            foreach (var (table, column, principal) in SameTenantKeys)
            {
                migrationBuilder.Sql($"ALTER TABLE {table} ADD CONSTRAINT fk_{table}_{column}_same_tenant " +
                    $"FOREIGN KEY (tenant_id, {column}) REFERENCES {principal} (tenant_id, id);");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (table, column, _) in SameTenantKeys)
            {
                migrationBuilder.Sql($"ALTER TABLE {table} DROP CONSTRAINT IF EXISTS fk_{table}_{column}_same_tenant;");
            }
            migrationBuilder.Sql("ALTER TABLE training_programs DROP CONSTRAINT IF EXISTS ak_training_programs_tenant_id_id;");

            // New enrolment statuses back to the old ones; open seats in programs without a limit get the old default of 30.
            migrationBuilder.Sql("UPDATE training_enrollments SET status = CASE status WHEN 2 THEN 3 WHEN 3 THEN 4 ELSE status END;");
            migrationBuilder.Sql("UPDATE training_programs SET capacity = GREATEST(30, (SELECT COUNT(*) FROM training_enrollments e WHERE e.training_program_id = training_programs.id)) WHERE capacity IS NULL;");
            migrationBuilder.Sql("UPDATE training_programs SET description = '' WHERE description IS NULL;");

            migrationBuilder.DropForeignKey(
                name: "fk_training_enrollments_employees_employee_id",
                table: "training_enrollments");

            migrationBuilder.DropIndex(
                name: "ix_training_programs_company_id_status_start_date",
                table: "training_programs");

            migrationBuilder.DropIndex(
                name: "ix_training_enrollments_company_id_employee_id",
                table: "training_enrollments");

            migrationBuilder.DropColumn(
                name: "allow_self_enrol",
                table: "training_programs");

            migrationBuilder.DropColumn(
                name: "cancel_reason",
                table: "training_programs");

            migrationBuilder.DropColumn(
                name: "category",
                table: "training_programs");

            migrationBuilder.DropColumn(
                name: "completed_at",
                table: "training_programs");

            migrationBuilder.DropColumn(
                name: "location",
                table: "training_programs");

            migrationBuilder.DropColumn(
                name: "mode",
                table: "training_programs");

            migrationBuilder.DropColumn(
                name: "status",
                table: "training_programs");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "training_enrollments");

            migrationBuilder.DropColumn(
                name: "enrolled_at",
                table: "training_enrollments");

            migrationBuilder.DropColumn(
                name: "feedback",
                table: "training_enrollments");

            migrationBuilder.DropColumn(
                name: "feedback_at",
                table: "training_enrollments");

            migrationBuilder.DropColumn(
                name: "nominated_by_name",
                table: "training_enrollments");

            migrationBuilder.DropColumn(
                name: "rating",
                table: "training_enrollments");

            migrationBuilder.DropColumn(
                name: "score",
                table: "training_enrollments");

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "training_programs",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "capacity",
                table: "training_programs",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "fk_training_enrollments_employees_employee_id",
                table: "training_enrollments",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
