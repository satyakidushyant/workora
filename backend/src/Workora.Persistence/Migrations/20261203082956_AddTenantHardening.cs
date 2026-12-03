using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantHardening : Migration
    {
        private static readonly string[] CompositePrincipals =
        {
            "companies", "departments", "designations", "branches", "employees", "leave_types", "payroll_runs"
        };

        private static readonly (string Table, string Column, string Principal)[] CompositeForeignKeys =
        {
            ("departments", "company_id", "companies"),
            ("employees", "company_id", "companies"),
            ("employees", "department_id", "departments"),
            ("employees", "designation_id", "designations"),
            ("employees", "branch_id", "branches"),
            ("employees", "manager_id", "employees"),
            ("payroll_runs", "company_id", "companies"),
            ("payslips", "payroll_run_id", "payroll_runs"),
            ("payslips", "employee_id", "employees"),
            ("leave_requests", "employee_id", "employees"),
            ("leave_requests", "leave_type_id", "leave_types")
        };

        // Tenant rows: visible to the matching tenant session or with app.bypass_rls = on (system / platform scope).
        // Nullable tenant_id: platform rows (NULL) are hidden from tenant sessions, except system roles, which every
        // tenant shares; a tenant session may still write a row without a tenant (the stamping interceptor fills it).
        private const string EnableRowLevelSecuritySql = """
            DO $$
            DECLARE
                t record;
                tenant_match text := '(current_setting(''app.bypass_rls'', true) = ''on'' OR tenant_id = NULLIF(current_setting(''app.tenant_id'', true), '''')::int)';
                using_expr text;
                check_expr text;
            BEGIN
                FOR t IN
                    SELECT c.table_name, c.is_nullable
                    FROM information_schema.columns c
                    JOIN information_schema.tables tb ON tb.table_schema = c.table_schema AND tb.table_name = c.table_name
                    WHERE c.table_schema = 'public' AND c.column_name = 'tenant_id' AND tb.table_type = 'BASE TABLE'
                LOOP
                    using_expr := tenant_match;
                    check_expr := tenant_match;
                    IF t.is_nullable = 'YES' THEN
                        check_expr := '(tenant_id IS NULL OR ' || tenant_match || ')';
                        IF t.table_name = 'roles' THEN
                            using_expr := check_expr;
                        END IF;
                    END IF;

                    EXECUTE format('ALTER TABLE %I ENABLE ROW LEVEL SECURITY', t.table_name);
                    EXECUTE format('DROP POLICY IF EXISTS tenant_isolation ON %I', t.table_name);
                    EXECUTE format('CREATE POLICY tenant_isolation ON %I USING %s WITH CHECK %s', t.table_name, using_expr, check_expr);
                END LOOP;
            END $$;
            """;

        private const string DisableRowLevelSecuritySql = """
            DO $$
            DECLARE t record;
            BEGIN
                FOR t IN
                    SELECT c.table_name
                    FROM information_schema.columns c
                    JOIN information_schema.tables tb ON tb.table_schema = c.table_schema AND tb.table_name = c.table_name
                    WHERE c.table_schema = 'public' AND c.column_name = 'tenant_id' AND tb.table_type = 'BASE TABLE'
                LOOP
                    EXECUTE format('DROP POLICY IF EXISTS tenant_isolation ON %I', t.table_name);
                    EXECUTE format('ALTER TABLE %I DISABLE ROW LEVEL SECURITY', t.table_name);
                END LOOP;
            END $$;
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "cancelled_at",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "data_purged_at",
                table: "tenants",
                type: "timestamp with time zone",
                nullable: true);

            // MT-DB-03: composite foreign keys, so the database itself rejects a link to another tenant's row.
            // A principal needs a unique (tenant_id, id) key for the composite reference.
            foreach (var principal in CompositePrincipals)
            {
                migrationBuilder.Sql($"ALTER TABLE {principal} ADD CONSTRAINT ak_{principal}_tenant_id_id UNIQUE (tenant_id, id);");
            }

            foreach (var (table, column, principal) in CompositeForeignKeys)
            {
                migrationBuilder.Sql(
                    $"ALTER TABLE {table} ADD CONSTRAINT fk_{table}_{column}_same_tenant " +
                    $"FOREIGN KEY (tenant_id, {column}) REFERENCES {principal} (tenant_id, id);");
            }

            // §5.5 (L4): row-level security on every table with a tenant_id column. Policies bind roles that do not own
            // the table (the application role, see backend/scripts/rls/create_app_role.sql); the owner used by
            // migrations is not affected. The application sets app.tenant_id / app.bypass_rls per connection.
            migrationBuilder.Sql(EnableRowLevelSecuritySql);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(DisableRowLevelSecuritySql);

            foreach (var (table, column, _) in CompositeForeignKeys)
            {
                migrationBuilder.Sql($"ALTER TABLE {table} DROP CONSTRAINT IF EXISTS fk_{table}_{column}_same_tenant;");
            }

            foreach (var principal in CompositePrincipals)
            {
                migrationBuilder.Sql($"ALTER TABLE {principal} DROP CONSTRAINT IF EXISTS ak_{principal}_tenant_id_id;");
            }

            migrationBuilder.DropColumn(
                name: "cancelled_at",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "data_purged_at",
                table: "tenants");
        }
    }
}
