using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOnboardingWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "employee_onboardings");

            migrationBuilder.RenameColumn(
                name: "task_name",
                table: "onboarding_checklists",
                newName: "title");

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "onboarding_checklists",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "onboarding_checklists",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "document_type",
                table: "onboarding_checklists",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "due_days",
                table: "onboarding_checklists",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "owner",
                table: "onboarding_checklists",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "sort_order",
                table: "onboarding_checklists",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // The free-text role becomes an owner (HR=1, IT=2, Admin=3, Manager=4, Employee=5); anything else goes to HR.
            migrationBuilder.Sql("""
                UPDATE onboarding_checklists SET owner = CASE lower(trim(assigned_role))
                    WHEN 'it' THEN 2 WHEN 'admin' THEN 3 WHEN 'manager' THEN 4 WHEN 'employee' THEN 5 ELSE 1 END;
                """);
            migrationBuilder.DropColumn(
                name: "assigned_role",
                table: "onboarding_checklists");

            // The checklist was per tenant; it now belongs to a company: the tenant's first one. Rows of a tenant without a company cannot be kept.
            migrationBuilder.Sql("""
                UPDATE onboarding_checklists c SET company_id = co.id
                FROM (SELECT tenant_id, min(id) AS id FROM companies GROUP BY tenant_id) co
                WHERE co.tenant_id = c.tenant_id;
                DELETE FROM onboarding_checklists WHERE company_id = 0;
                UPDATE onboarding_checklists c SET sort_order = r.rn
                FROM (SELECT id, row_number() OVER (PARTITION BY company_id ORDER BY id) AS rn FROM onboarding_checklists) r
                WHERE r.id = c.id;
                """);

            migrationBuilder.CreateTable(
                name: "onboardings",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    employee_id = table.Column<int>(type: "integer", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancel_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("pk_onboardings", x => x.id);
                    table.ForeignKey(
                        name: "fk_onboardings_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "onboarding_items",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    onboarding_id = table.Column<int>(type: "integer", nullable: false),
                    checklist_id = table.Column<int>(type: "integer", nullable: true),
                    title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    owner = table.Column<int>(type: "integer", nullable: false),
                    is_mandatory = table.Column<bool>(type: "boolean", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    document_type = table.Column<int>(type: "integer", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    file_key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    completed_by_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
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
                    table.PrimaryKey("pk_onboarding_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_onboarding_items_onboarding_checklists_checklist_id",
                        column: x => x.checklist_id,
                        principalTable: "onboarding_checklists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_onboarding_items_onboardings_onboarding_id",
                        column: x => x.onboarding_id,
                        principalTable: "onboardings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_onboarding_checklists_company_id_sort_order",
                table: "onboarding_checklists",
                columns: new[] { "company_id", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "ix_onboarding_items_checklist_id",
                table: "onboarding_items",
                column: "checklist_id");

            migrationBuilder.CreateIndex(
                name: "ix_onboarding_items_onboarding_id",
                table: "onboarding_items",
                column: "onboarding_id");

            migrationBuilder.CreateIndex(
                name: "ix_onboarding_items_tenant_id",
                table: "onboarding_items",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_onboardings_company_id_status",
                table: "onboardings",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_onboardings_employee_id",
                table: "onboardings",
                column: "employee_id",
                unique: true,
                filter: "status <> 3");

            migrationBuilder.CreateIndex(
                name: "ix_onboardings_tenant_id",
                table: "onboardings",
                column: "tenant_id");

            // §5.3 (L3): references stay inside the tenant.
            migrationBuilder.Sql("ALTER TABLE onboarding_checklists ADD CONSTRAINT ak_onboarding_checklists_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE onboardings ADD CONSTRAINT ak_onboardings_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE onboarding_checklists ADD CONSTRAINT fk_onboarding_checklists_company_id_same_tenant " +
                "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE onboardings ADD CONSTRAINT fk_onboardings_company_id_same_tenant " +
                "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE onboardings ADD CONSTRAINT fk_onboardings_employee_id_same_tenant " +
                "FOREIGN KEY (tenant_id, employee_id) REFERENCES employees (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE onboarding_items ADD CONSTRAINT fk_onboarding_items_onboarding_id_same_tenant " +
                "FOREIGN KEY (tenant_id, onboarding_id) REFERENCES onboardings (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE onboarding_items ADD CONSTRAINT fk_onboarding_items_checklist_id_same_tenant " +
                "FOREIGN KEY (tenant_id, checklist_id) REFERENCES onboarding_checklists (tenant_id, id);");

            // §5.5 (L4): row-level security on the new tables.
            foreach (var table in new[] { "onboardings", "onboarding_items" })
            {
                migrationBuilder.Sql($"""
                    ALTER TABLE {table} ENABLE ROW LEVEL SECURITY;
                    DROP POLICY IF EXISTS tenant_isolation ON {table};
                    CREATE POLICY tenant_isolation ON {table}
                        USING (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int)
                        WITH CHECK (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int);
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "onboarding_items");

            migrationBuilder.DropTable(
                name: "onboardings");

            foreach (var name in new[] { "fk_onboarding_checklists_company_id_same_tenant", "ak_onboarding_checklists_tenant_id_id" })
            {
                migrationBuilder.Sql($"ALTER TABLE onboarding_checklists DROP CONSTRAINT IF EXISTS {name};");
            }

            migrationBuilder.AddColumn<string>(
                name: "assigned_role",
                table: "onboarding_checklists",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE onboarding_checklists SET assigned_role = CASE owner
                    WHEN 2 THEN 'IT' WHEN 3 THEN 'Admin' WHEN 4 THEN 'Manager' WHEN 5 THEN 'Employee' ELSE 'HR' END;
                """);

            migrationBuilder.DropIndex(
                name: "ix_onboarding_checklists_company_id_sort_order",
                table: "onboarding_checklists");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "onboarding_checklists");

            migrationBuilder.DropColumn(
                name: "description",
                table: "onboarding_checklists");

            migrationBuilder.DropColumn(
                name: "document_type",
                table: "onboarding_checklists");

            migrationBuilder.DropColumn(
                name: "due_days",
                table: "onboarding_checklists");

            migrationBuilder.DropColumn(
                name: "owner",
                table: "onboarding_checklists");

            migrationBuilder.DropColumn(
                name: "sort_order",
                table: "onboarding_checklists");

            migrationBuilder.RenameColumn(
                name: "title",
                table: "onboarding_checklists",
                newName: "task_name");

            migrationBuilder.CreateTable(
                name: "employee_onboardings",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    checklist_id = table.Column<int>(type: "integer", nullable: false),
                    employee_id = table.Column<int>(type: "integer", nullable: false),
                    verified_by_employee_id = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    is_completed = table.Column<bool>(type: "boolean", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    verified_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_employee_onboardings", x => x.id);
                    table.ForeignKey(
                        name: "fk_employee_onboardings_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_employee_onboardings_employees_verified_by_employee_id",
                        column: x => x.verified_by_employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_employee_onboardings_onboarding_checklists_checklist_id",
                        column: x => x.checklist_id,
                        principalTable: "onboarding_checklists",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_employee_onboardings_checklist_id",
                table: "employee_onboardings",
                column: "checklist_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_onboardings_employee_id_checklist_id",
                table: "employee_onboardings",
                columns: new[] { "employee_id", "checklist_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_employee_onboardings_tenant_id",
                table: "employee_onboardings",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_onboardings_verified_by_employee_id",
                table: "employee_onboardings",
                column: "verified_by_employee_id");

            // The old table had row-level security (AddTenantHardening); put it back.
            migrationBuilder.Sql("""
                ALTER TABLE employee_onboardings ENABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS tenant_isolation ON employee_onboardings;
                CREATE POLICY tenant_isolation ON employee_onboardings
                    USING (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int)
                    WITH CHECK (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int);
                """);
        }
    }
}
