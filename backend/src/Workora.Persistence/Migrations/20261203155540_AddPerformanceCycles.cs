using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceCycles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_appraisals_employees_employee_id",
                table: "appraisals");

            migrationBuilder.DropForeignKey(
                name: "fk_goals_employees_employee_id",
                table: "goals");

            migrationBuilder.DropIndex(
                name: "ix_goals_employee_id",
                table: "goals");

            migrationBuilder.DropIndex(
                name: "ix_appraisals_reviewer_employee_id",
                table: "appraisals");

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "goals",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "goals",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "completed_at",
                table: "goals",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "progress_note",
                table: "goals",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "progress_updated_at",
                table: "goals",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "set_by_name",
                table: "goals",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "self_review_comments",
                table: "appraisals",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "reviewer_employee_id",
                table: "appraisals",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "manager_review_comments",
                table: "appraisals",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "appraisals",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "final_comments",
                table: "appraisals",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "final_rating",
                table: "appraisals",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "finalized_at",
                table: "appraisals",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "finalized_by_name",
                table: "appraisals",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "manager_reviewed_at",
                table: "appraisals",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "manager_reviewed_by_name",
                table: "appraisals",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "self_review_skipped",
                table: "appraisals",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "self_reviewed_at",
                table: "appraisals",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "performance_cycles",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    period_end = table.Column<DateOnly>(type: "date", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_performance_cycles", x => x.id);
                });

            migrationBuilder.AddColumn<int>(
                name: "cycle_id",
                table: "appraisals",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Existing rows: company from the employee; one cycle per old period and year; old statuses and scores carried over.
            migrationBuilder.Sql("UPDATE appraisals a SET company_id = e.company_id FROM employees e WHERE e.id = a.employee_id;");
            migrationBuilder.Sql("UPDATE goals g SET company_id = e.company_id FROM employees e WHERE e.id = g.employee_id;");
            migrationBuilder.Sql("""
                INSERT INTO performance_cycles (uuid, tenant_id, company_id, name, period_start, period_end, due_date, status, is_active, is_deleted, created_at)
                SELECT gen_random_uuid(), x.tenant_id, x.company_id, x.name, make_date(x.year, 1, 1), make_date(x.year, 12, 31), make_date(x.year, 12, 31), 1, true, false, now()
                FROM (SELECT DISTINCT tenant_id, company_id, left(trim(period || ' ' || year), 100) AS name, year FROM appraisals) x;
                """);
            migrationBuilder.Sql("UPDATE appraisals a SET cycle_id = c.id FROM performance_cycles c " +
                "WHERE c.tenant_id = a.tenant_id AND c.company_id = a.company_id AND c.name = left(trim(a.period || ' ' || a.year), 100);");
            migrationBuilder.Sql("UPDATE appraisals SET final_rating = round(final_score)::int WHERE final_score IS NOT NULL;");
            migrationBuilder.Sql("UPDATE appraisals SET status = 5 WHERE status = 3 AND manager_review_rating IS NOT NULL;");
            migrationBuilder.Sql("UPDATE appraisals SET status = 2 WHERE status = 1;");

            migrationBuilder.DropColumn(
                name: "final_score",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "period",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "year",
                table: "appraisals");

            migrationBuilder.CreateIndex(
                name: "ix_goals_company_id_status",
                table: "goals",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_goals_employee_id_status",
                table: "goals",
                columns: new[] { "employee_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_appraisals_company_id_status",
                table: "appraisals",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_appraisals_cycle_id_employee_id",
                table: "appraisals",
                columns: new[] { "cycle_id", "employee_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_appraisals_reviewer_employee_id_status",
                table: "appraisals",
                columns: new[] { "reviewer_employee_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_performance_cycles_company_id_name",
                table: "performance_cycles",
                columns: new[] { "company_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_performance_cycles_tenant_id",
                table: "performance_cycles",
                column: "tenant_id");

            migrationBuilder.AddForeignKey(
                name: "fk_appraisals_employees_employee_id",
                table: "appraisals",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_appraisals_performance_cycles_cycle_id",
                table: "appraisals",
                column: "cycle_id",
                principalTable: "performance_cycles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_goals_employees_employee_id",
                table: "goals",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // MT-DB-03: the database rejects links to another tenant's company, cycle or employee.
            migrationBuilder.Sql("ALTER TABLE performance_cycles ADD CONSTRAINT ak_performance_cycles_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE performance_cycles ADD CONSTRAINT fk_performance_cycles_company_id_same_tenant " +
                "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE appraisals ADD CONSTRAINT fk_appraisals_company_id_same_tenant " +
                "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE appraisals ADD CONSTRAINT fk_appraisals_cycle_id_same_tenant " +
                "FOREIGN KEY (tenant_id, cycle_id) REFERENCES performance_cycles (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE appraisals ADD CONSTRAINT fk_appraisals_employee_id_same_tenant " +
                "FOREIGN KEY (tenant_id, employee_id) REFERENCES employees (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE appraisals ADD CONSTRAINT fk_appraisals_reviewer_employee_id_same_tenant " +
                "FOREIGN KEY (tenant_id, reviewer_employee_id) REFERENCES employees (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE goals ADD CONSTRAINT fk_goals_company_id_same_tenant " +
                "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE goals ADD CONSTRAINT fk_goals_employee_id_same_tenant " +
                "FOREIGN KEY (tenant_id, employee_id) REFERENCES employees (tenant_id, id);");

            // §5.5 (L4): row-level security on the new table.
            migrationBuilder.Sql("""
                ALTER TABLE performance_cycles ENABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS tenant_isolation ON performance_cycles;
                CREATE POLICY tenant_isolation ON performance_cycles
                    USING (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int)
                    WITH CHECK (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (table, name) in new[]
            {
                ("goals", "fk_goals_employee_id_same_tenant"), ("goals", "fk_goals_company_id_same_tenant"),
                ("appraisals", "fk_appraisals_reviewer_employee_id_same_tenant"), ("appraisals", "fk_appraisals_employee_id_same_tenant"),
                ("appraisals", "fk_appraisals_cycle_id_same_tenant"), ("appraisals", "fk_appraisals_company_id_same_tenant"),
                ("performance_cycles", "fk_performance_cycles_company_id_same_tenant"), ("performance_cycles", "ak_performance_cycles_tenant_id_id")
            })
                migrationBuilder.Sql($"ALTER TABLE {table} DROP CONSTRAINT IF EXISTS {name};");

            migrationBuilder.DropForeignKey(
                name: "fk_appraisals_employees_employee_id",
                table: "appraisals");

            migrationBuilder.DropForeignKey(
                name: "fk_appraisals_performance_cycles_cycle_id",
                table: "appraisals");

            migrationBuilder.DropForeignKey(
                name: "fk_goals_employees_employee_id",
                table: "goals");

            migrationBuilder.DropTable(
                name: "performance_cycles");

            migrationBuilder.DropIndex(
                name: "ix_goals_company_id_status",
                table: "goals");

            migrationBuilder.DropIndex(
                name: "ix_goals_employee_id_status",
                table: "goals");

            migrationBuilder.DropIndex(
                name: "ix_appraisals_company_id_status",
                table: "appraisals");

            migrationBuilder.DropIndex(
                name: "ix_appraisals_cycle_id_employee_id",
                table: "appraisals");

            migrationBuilder.DropIndex(
                name: "ix_appraisals_reviewer_employee_id_status",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "goals");

            migrationBuilder.DropColumn(
                name: "completed_at",
                table: "goals");

            migrationBuilder.DropColumn(
                name: "progress_note",
                table: "goals");

            migrationBuilder.DropColumn(
                name: "progress_updated_at",
                table: "goals");

            migrationBuilder.DropColumn(
                name: "set_by_name",
                table: "goals");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "final_comments",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "final_rating",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "finalized_at",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "finalized_by_name",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "manager_reviewed_at",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "manager_reviewed_by_name",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "self_review_skipped",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "self_reviewed_at",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "cycle_id",
                table: "appraisals");

            migrationBuilder.AddColumn<int>(
                name: "year",
                table: "appraisals",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "goals",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "self_review_comments",
                table: "appraisals",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(4000)",
                oldMaxLength: 4000,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "reviewer_employee_id",
                table: "appraisals",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "manager_review_comments",
                table: "appraisals",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(4000)",
                oldMaxLength: 4000,
                oldNullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "final_score",
                table: "appraisals",
                type: "numeric(3,2)",
                precision: 3,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "period",
                table: "appraisals",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "ix_goals_employee_id",
                table: "goals",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_appraisals_reviewer_employee_id",
                table: "appraisals",
                column: "reviewer_employee_id");

            migrationBuilder.AddForeignKey(
                name: "fk_appraisals_employees_employee_id",
                table: "appraisals",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_goals_employees_employee_id",
                table: "goals",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
