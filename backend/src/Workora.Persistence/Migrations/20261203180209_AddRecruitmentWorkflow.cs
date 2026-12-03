using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRecruitmentWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_interviews_interviewer_employee_id",
                table: "interviews");

            migrationBuilder.AddColumn<int>(
                name: "openings",
                table: "job_postings",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<string>(
                name: "notes",
                table: "job_offers",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "decline_reason",
                table: "job_offers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "designation_id",
                table: "job_offers",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "link_expires_at",
                table: "job_offers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "token_hash",
                table: "job_offers",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "result",
                table: "interviews",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "round",
                table: "interviews",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "candidates",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "employee_id",
                table: "candidates",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "hired_at",
                table: "candidates",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source",
                table: "candidates",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            // Candidates carry the company of their job posting.
            migrationBuilder.Sql("UPDATE candidates c SET company_id = j.company_id FROM job_postings j WHERE j.id = c.job_posting_id;");
            // Existing rounds are numbered per candidate in the order they were scheduled.
            migrationBuilder.Sql("UPDATE interviews i SET round = r.rn FROM (SELECT id, row_number() OVER (PARTITION BY candidate_id ORDER BY scheduled_at, id) AS rn " +
                "FROM interviews WHERE status <> 3) r WHERE r.id = i.id;");
            // Sent offers keep their deadline (end of the expiry day); they have no link yet, so they can be sent again.
            migrationBuilder.Sql("UPDATE job_offers SET link_expires_at = (expiry_date + 1)::timestamp AT TIME ZONE 'UTC' WHERE status = 2;");

            migrationBuilder.DropColumn(
                name: "expiry_date",
                table: "job_offers");

            migrationBuilder.CreateTable(
                name: "candidate_notes",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    candidate_id = table.Column<int>(type: "integer", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    author_user_id = table.Column<int>(type: "integer", nullable: true),
                    author_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    body = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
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
                    table.PrimaryKey("pk_candidate_notes", x => x.id);
                    table.ForeignKey(
                        name: "fk_candidate_notes_candidates_candidate_id",
                        column: x => x.candidate_id,
                        principalTable: "candidates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_job_postings_company_id_status",
                table: "job_postings",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_job_offers_designation_id",
                table: "job_offers",
                column: "designation_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_offers_token_hash",
                table: "job_offers",
                column: "token_hash",
                unique: true,
                filter: "token_hash IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_interviews_interviewer_employee_id_status",
                table: "interviews",
                columns: new[] { "interviewer_employee_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_candidates_company_id_stage",
                table: "candidates",
                columns: new[] { "company_id", "stage" });

            migrationBuilder.CreateIndex(
                name: "ix_candidates_employee_id",
                table: "candidates",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_candidate_notes_candidate_id_created_at",
                table: "candidate_notes",
                columns: new[] { "candidate_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_candidate_notes_tenant_id",
                table: "candidate_notes",
                column: "tenant_id");

            migrationBuilder.AddForeignKey(
                name: "fk_candidates_employees_employee_id",
                table: "candidates",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_job_offers_designations_designation_id",
                table: "job_offers",
                column: "designation_id",
                principalTable: "designations",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // MT-DB-03: the database rejects links to another tenant's company, department, posting, candidate, employee or designation.
            migrationBuilder.Sql("ALTER TABLE job_postings ADD CONSTRAINT ak_job_postings_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE candidates ADD CONSTRAINT ak_candidates_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE job_postings ADD CONSTRAINT fk_job_postings_company_id_same_tenant " +
                "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE job_postings ADD CONSTRAINT fk_job_postings_department_id_same_tenant " +
                "FOREIGN KEY (tenant_id, department_id) REFERENCES departments (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE candidates ADD CONSTRAINT fk_candidates_company_id_same_tenant " +
                "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE candidates ADD CONSTRAINT fk_candidates_job_posting_id_same_tenant " +
                "FOREIGN KEY (tenant_id, job_posting_id) REFERENCES job_postings (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE candidates ADD CONSTRAINT fk_candidates_employee_id_same_tenant " +
                "FOREIGN KEY (tenant_id, employee_id) REFERENCES employees (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE interviews ADD CONSTRAINT fk_interviews_candidate_id_same_tenant " +
                "FOREIGN KEY (tenant_id, candidate_id) REFERENCES candidates (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE interviews ADD CONSTRAINT fk_interviews_interviewer_employee_id_same_tenant " +
                "FOREIGN KEY (tenant_id, interviewer_employee_id) REFERENCES employees (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE job_offers ADD CONSTRAINT fk_job_offers_candidate_id_same_tenant " +
                "FOREIGN KEY (tenant_id, candidate_id) REFERENCES candidates (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE job_offers ADD CONSTRAINT fk_job_offers_designation_id_same_tenant " +
                "FOREIGN KEY (tenant_id, designation_id) REFERENCES designations (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE candidate_notes ADD CONSTRAINT fk_candidate_notes_candidate_id_same_tenant " +
                "FOREIGN KEY (tenant_id, candidate_id) REFERENCES candidates (tenant_id, id);");

            // §5.5 (L4): row-level security on the new table.
            migrationBuilder.Sql("""
                ALTER TABLE candidate_notes ENABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS tenant_isolation ON candidate_notes;
                CREATE POLICY tenant_isolation ON candidate_notes
                    USING (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int)
                    WITH CHECK (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (table, name) in new[]
            {
                ("candidate_notes", "fk_candidate_notes_candidate_id_same_tenant"), ("job_offers", "fk_job_offers_designation_id_same_tenant"),
                ("job_offers", "fk_job_offers_candidate_id_same_tenant"), ("interviews", "fk_interviews_interviewer_employee_id_same_tenant"),
                ("interviews", "fk_interviews_candidate_id_same_tenant"), ("candidates", "fk_candidates_employee_id_same_tenant"),
                ("candidates", "fk_candidates_job_posting_id_same_tenant"), ("candidates", "fk_candidates_company_id_same_tenant"),
                ("job_postings", "fk_job_postings_department_id_same_tenant"), ("job_postings", "fk_job_postings_company_id_same_tenant"),
                ("candidates", "ak_candidates_tenant_id_id"), ("job_postings", "ak_job_postings_tenant_id_id")
            })
            {
                migrationBuilder.Sql($"ALTER TABLE {table} DROP CONSTRAINT IF EXISTS {name};");
            }

            migrationBuilder.DropForeignKey(
                name: "fk_candidates_employees_employee_id",
                table: "candidates");

            migrationBuilder.DropForeignKey(
                name: "fk_job_offers_designations_designation_id",
                table: "job_offers");

            migrationBuilder.DropTable(
                name: "candidate_notes");

            migrationBuilder.DropIndex(
                name: "ix_job_postings_company_id_status",
                table: "job_postings");

            migrationBuilder.DropIndex(
                name: "ix_job_offers_designation_id",
                table: "job_offers");

            migrationBuilder.DropIndex(
                name: "ix_job_offers_token_hash",
                table: "job_offers");

            migrationBuilder.DropIndex(
                name: "ix_interviews_interviewer_employee_id_status",
                table: "interviews");

            migrationBuilder.DropIndex(
                name: "ix_candidates_company_id_stage",
                table: "candidates");

            migrationBuilder.DropIndex(
                name: "ix_candidates_employee_id",
                table: "candidates");

            migrationBuilder.DropColumn(
                name: "openings",
                table: "job_postings");

            migrationBuilder.DropColumn(
                name: "decline_reason",
                table: "job_offers");

            migrationBuilder.DropColumn(
                name: "designation_id",
                table: "job_offers");

            migrationBuilder.AddColumn<DateOnly>(
                name: "expiry_date",
                table: "job_offers",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.Sql("UPDATE job_offers SET expiry_date = coalesce((link_expires_at AT TIME ZONE 'UTC')::date, joining_date);");

            migrationBuilder.DropColumn(
                name: "link_expires_at",
                table: "job_offers");

            migrationBuilder.DropColumn(
                name: "token_hash",
                table: "job_offers");

            migrationBuilder.DropColumn(
                name: "result",
                table: "interviews");

            migrationBuilder.DropColumn(
                name: "round",
                table: "interviews");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "candidates");

            migrationBuilder.DropColumn(
                name: "employee_id",
                table: "candidates");

            migrationBuilder.DropColumn(
                name: "hired_at",
                table: "candidates");

            migrationBuilder.DropColumn(
                name: "source",
                table: "candidates");

            migrationBuilder.Sql("UPDATE job_offers SET notes = left(notes, 1000) WHERE length(notes) > 1000;");

            migrationBuilder.AlterColumn<string>(
                name: "notes",
                table: "job_offers",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_interviews_interviewer_employee_id",
                table: "interviews",
                column: "interviewer_employee_id");
        }
    }
}
