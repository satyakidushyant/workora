using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriptionsAndModuleLicensing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "security_version",
                table: "users",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "code",
                table: "subscription_plans",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "is_public",
                table: "subscription_plans",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "max_companies",
                table: "subscription_plans",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "trial_days",
                table: "subscription_plans",
                type: "integer",
                nullable: false,
                defaultValue: 14);

            migrationBuilder.CreateTable(
                name: "plan_modules",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    plan_id = table.Column<int>(type: "integer", nullable: false),
                    module_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_plan_modules", x => x.id);
                    table.ForeignKey(
                        name: "fk_plan_modules_subscription_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "subscription_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tenant_module_overrides",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    module_code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tenant_module_overrides", x => x.id);
                    table.ForeignKey(
                        name: "fk_tenant_module_overrides_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tenant_subscriptions",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    plan_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    grace_until = table.Column<DateOnly>(type: "date", nullable: true),
                    seat_limit = table.Column<int>(type: "integer", nullable: false),
                    company_limit = table.Column<int>(type: "integer", nullable: false),
                    is_current = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("pk_tenant_subscriptions", x => x.id);
                    table.ForeignKey(
                        name: "fk_tenant_subscriptions_subscription_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "subscription_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_tenant_subscriptions_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Existing plans get a code from their name (unique, upper case); duplicates get the id appended.
            migrationBuilder.Sql("""
                UPDATE subscription_plans
                SET code = left(upper(regexp_replace(name, '[^A-Za-z0-9]+', '_', 'g')), 30);

                UPDATE subscription_plans p
                SET code = left(p.code, 24) || '_' || p.id
                WHERE EXISTS (SELECT 1 FROM subscription_plans o WHERE o.code = p.code AND o.id < p.id);
                """);

            migrationBuilder.CreateIndex(
                name: "ix_subscription_plans_code",
                table: "subscription_plans",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_plan_modules_plan_id_module_code",
                table: "plan_modules",
                columns: new[] { "plan_id", "module_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_plan_modules_uuid",
                table: "plan_modules",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tenant_module_overrides_tenant_id",
                table: "tenant_module_overrides",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_tenant_module_overrides_tenant_id_module_code",
                table: "tenant_module_overrides",
                columns: new[] { "tenant_id", "module_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tenant_module_overrides_uuid",
                table: "tenant_module_overrides",
                column: "uuid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tenant_subscriptions_plan_id",
                table: "tenant_subscriptions",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_tenant_subscriptions_tenant_id_current",
                table: "tenant_subscriptions",
                column: "tenant_id",
                unique: true,
                filter: "is_current");

            migrationBuilder.CreateIndex(
                name: "ix_tenant_subscriptions_uuid",
                table: "tenant_subscriptions",
                column: "uuid",
                unique: true);

            // Every existing organization gets a current subscription so module licensing and caps apply.
            // They go on a non-public LEGACY plan with every module and high limits: nothing they use today
            // is taken away. The platform moves them to a real plan later.
            migrationBuilder.Sql("""
                INSERT INTO subscription_plans
                    (name, description, price, max_employees, billing_cycle, code, max_companies, trial_days, is_public,
                     uuid, is_active, created_at, is_deleted)
                SELECT 'Legacy', 'Plan of organizations created before plans were enforced (all modules).', 0, 100000,
                       'Monthly', 'LEGACY', 100, 0, false, gen_random_uuid(), true, now(), false
                WHERE EXISTS (SELECT 1 FROM tenants)
                  AND NOT EXISTS (SELECT 1 FROM subscription_plans WHERE code = 'LEGACY');

                INSERT INTO plan_modules (plan_id, module_code, uuid, is_active)
                SELECT p.id, m.code, gen_random_uuid(), true
                FROM subscription_plans p
                CROSS JOIN (VALUES ('AUTH'), ('USERS'), ('ROLES'), ('COMPANY'), ('BRANCHES'), ('DEPARTMENTS'), ('DESIGNATIONS'), ('FINANCIAL_YEAR'), ('HOLIDAYS'), ('WEEKLY_OFF'), ('EMPLOYEE'), ('RECRUITMENT'), ('ONBOARDING'), ('LIFECYCLE'), ('ATTENDANCE'), ('OVERTIME'), ('REGULARIZATION'), ('SHIFTS'), ('LEAVE_TYPES'), ('LEAVE_MGMT'), ('SALARY_STRUCT'), ('SALARY_REVISE'), ('LOANS'), ('EXPENSES'), ('FIELD_TRACK'), ('PAYROLL'), ('COMPLIANCE'), ('ASSETS'), ('TASKS'), ('PERFORMANCE'), ('HELPDESK'), ('DOCUMENTS'), ('POLICIES'), ('WORKORA_AI'), ('NOTIFICATIONS'), ('REPORTS')) AS m(code)
                WHERE p.code = 'LEGACY'
                ON CONFLICT DO NOTHING;

                INSERT INTO tenant_subscriptions
                    (plan_id, status, start_date, end_date, grace_until, seat_limit, company_limit, is_current,
                     uuid, is_active, created_at, is_deleted, tenant_id)
                SELECT p.id,
                       CASE WHEN t.status = 'Trial' THEN 'Trial' ELSE 'Active' END,
                       t.created_at::date,
                       CASE WHEN t.status = 'Trial' THEN current_date + 30 ELSE NULL END,
                       NULL, p.max_employees, p.max_companies, true,
                       gen_random_uuid(), true, now(), false, t.id
                FROM tenants t
                CROSS JOIN subscription_plans p
                WHERE p.code = 'LEGACY'
                  AND NOT EXISTS (SELECT 1 FROM tenant_subscriptions s WHERE s.tenant_id = t.id AND s.is_current);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "plan_modules");

            migrationBuilder.DropTable(
                name: "tenant_module_overrides");

            migrationBuilder.DropTable(
                name: "tenant_subscriptions");

            migrationBuilder.DropIndex(
                name: "ix_subscription_plans_code",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "security_version",
                table: "users");

            migrationBuilder.DropColumn(
                name: "code",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "is_public",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "max_companies",
                table: "subscription_plans");

            migrationBuilder.DropColumn(
                name: "trial_days",
                table: "subscription_plans");
        }
    }
}
