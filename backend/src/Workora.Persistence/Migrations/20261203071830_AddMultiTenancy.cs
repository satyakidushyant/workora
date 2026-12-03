using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiTenancy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_employees_email",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "ix_employees_employee_code",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "ix_employees_national_id",
                table: "employees");

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "users",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "training_programs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "training_enrollments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "task_items",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "system_settings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "shifts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "salary_structures",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "salary_components",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "is_platform_role",
                table: "roles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "roles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "refresh_tokens",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "policy_acknowledgments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "policies",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "payslips",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "payslip_items",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "payroll_runs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "password_reset_tokens",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "overtime_requests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "onboarding_checklists",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "notifications",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "login_audit_logs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "loan_records",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "loan_emi_schedules",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "leave_types",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "leave_requests",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "leave_balances",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "leave_approvals",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "job_postings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "job_offers",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "interviews",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "holidays",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "helpdesk_tickets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "helpdesk_ticket_comments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "goals",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "financial_years",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "field_visits",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "field_gps_pings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "expense_claims",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "employees",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "employees",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "employee_shift_assignments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "employee_salary_assignments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "employee_onboardings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "employee_employment_history",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "employee_emergency_contacts",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "employee_bank_details",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "documents",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "designations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "departments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "companies",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "candidates",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "branches",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "audit_logs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "attendance_records",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "attendance_corrections",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "assets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "asset_assignments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "tenant_id",
                table: "appraisals",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "tenants",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    legal_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    primary_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    phone = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    country_code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false, defaultValue: "IN"),
                    time_zone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, defaultValue: "Asia/Kolkata"),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    suspended_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tenants", x => x.id);
                });

            // Give existing data a tenant before the tenant foreign keys and unique indexes are created.
            migrationBuilder.Sql(MultiTenancyBackfill.Sql);

            migrationBuilder.CreateIndex(
                name: "ix_users_tenant_id",
                table: "users",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_training_programs_tenant_id",
                table: "training_programs",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_training_enrollments_tenant_id",
                table: "training_enrollments",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_task_items_tenant_id",
                table: "task_items",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_system_settings_tenant_id",
                table: "system_settings",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_shifts_tenant_id",
                table: "shifts",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_salary_structures_tenant_id",
                table: "salary_structures",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_salary_components_tenant_id",
                table: "salary_components",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_roles_tenant_id",
                table: "roles",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_tenant_id",
                table: "refresh_tokens",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_policy_acknowledgments_tenant_id",
                table: "policy_acknowledgments",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_policies_tenant_id",
                table: "policies",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_payslips_tenant_id",
                table: "payslips",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_payslip_items_tenant_id",
                table: "payslip_items",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_payroll_runs_tenant_id",
                table: "payroll_runs",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_password_reset_tokens_tenant_id",
                table: "password_reset_tokens",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_overtime_requests_tenant_id",
                table: "overtime_requests",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_onboarding_checklists_tenant_id",
                table: "onboarding_checklists",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_tenant_id",
                table: "notifications",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_login_audit_logs_tenant_id",
                table: "login_audit_logs",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_loan_records_tenant_id",
                table: "loan_records",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_loan_emi_schedules_tenant_id",
                table: "loan_emi_schedules",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_leave_types_tenant_id",
                table: "leave_types",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_leave_requests_tenant_id",
                table: "leave_requests",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_leave_balances_tenant_id",
                table: "leave_balances",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_leave_approvals_tenant_id",
                table: "leave_approvals",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_postings_tenant_id",
                table: "job_postings",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_offers_tenant_id",
                table: "job_offers",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_interviews_tenant_id",
                table: "interviews",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_holidays_tenant_id",
                table: "holidays",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_helpdesk_tickets_tenant_id",
                table: "helpdesk_tickets",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_helpdesk_ticket_comments_tenant_id",
                table: "helpdesk_ticket_comments",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_goals_tenant_id",
                table: "goals",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_financial_years_tenant_id",
                table: "financial_years",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_visits_tenant_id",
                table: "field_visits",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_gps_pings_tenant_id",
                table: "field_gps_pings",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_expense_claims_tenant_id",
                table: "expense_claims",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_employees_company_id_employee_code",
                table: "employees",
                columns: new[] { "company_id", "employee_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_employees_tenant_id",
                table: "employees",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_employees_tenant_id_email",
                table: "employees",
                columns: new[] { "tenant_id", "email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_employees_tenant_id_national_id",
                table: "employees",
                columns: new[] { "tenant_id", "national_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_employee_shift_assignments_tenant_id",
                table: "employee_shift_assignments",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_salary_assignments_tenant_id",
                table: "employee_salary_assignments",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_onboardings_tenant_id",
                table: "employee_onboardings",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_employment_history_tenant_id",
                table: "employee_employment_history",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_emergency_contacts_tenant_id",
                table: "employee_emergency_contacts",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_bank_details_tenant_id",
                table: "employee_bank_details",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_documents_tenant_id",
                table: "documents",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_designations_tenant_id",
                table: "designations",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_departments_tenant_id",
                table: "departments",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_companies_tenant_id",
                table: "companies",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_candidates_tenant_id",
                table: "candidates",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_branches_tenant_id",
                table: "branches",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_tenant_id",
                table: "audit_logs",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_attendance_records_tenant_id",
                table: "attendance_records",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_attendance_corrections_tenant_id",
                table: "attendance_corrections",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_assets_tenant_id",
                table: "assets",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_asset_assignments_tenant_id",
                table: "asset_assignments",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_appraisals_tenant_id",
                table: "appraisals",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_tenants_code",
                table: "tenants",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tenants_uuid",
                table: "tenants",
                column: "uuid",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_companies_tenants_tenant_id",
                table: "companies",
                column: "tenant_id",
                principalTable: "tenants",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_employees_companies_company_id",
                table: "employees",
                column: "company_id",
                principalTable: "companies",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_companies_tenants_tenant_id",
                table: "companies");

            migrationBuilder.DropForeignKey(
                name: "fk_employees_companies_company_id",
                table: "employees");

            migrationBuilder.DropTable(
                name: "tenants");

            migrationBuilder.DropIndex(
                name: "ix_users_tenant_id",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ix_training_programs_tenant_id",
                table: "training_programs");

            migrationBuilder.DropIndex(
                name: "ix_training_enrollments_tenant_id",
                table: "training_enrollments");

            migrationBuilder.DropIndex(
                name: "ix_task_items_tenant_id",
                table: "task_items");

            migrationBuilder.DropIndex(
                name: "ix_system_settings_tenant_id",
                table: "system_settings");

            migrationBuilder.DropIndex(
                name: "ix_shifts_tenant_id",
                table: "shifts");

            migrationBuilder.DropIndex(
                name: "ix_salary_structures_tenant_id",
                table: "salary_structures");

            migrationBuilder.DropIndex(
                name: "ix_salary_components_tenant_id",
                table: "salary_components");

            migrationBuilder.DropIndex(
                name: "ix_roles_tenant_id",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_refresh_tokens_tenant_id",
                table: "refresh_tokens");

            migrationBuilder.DropIndex(
                name: "ix_policy_acknowledgments_tenant_id",
                table: "policy_acknowledgments");

            migrationBuilder.DropIndex(
                name: "ix_policies_tenant_id",
                table: "policies");

            migrationBuilder.DropIndex(
                name: "ix_payslips_tenant_id",
                table: "payslips");

            migrationBuilder.DropIndex(
                name: "ix_payslip_items_tenant_id",
                table: "payslip_items");

            migrationBuilder.DropIndex(
                name: "ix_payroll_runs_tenant_id",
                table: "payroll_runs");

            migrationBuilder.DropIndex(
                name: "ix_password_reset_tokens_tenant_id",
                table: "password_reset_tokens");

            migrationBuilder.DropIndex(
                name: "ix_overtime_requests_tenant_id",
                table: "overtime_requests");

            migrationBuilder.DropIndex(
                name: "ix_onboarding_checklists_tenant_id",
                table: "onboarding_checklists");

            migrationBuilder.DropIndex(
                name: "ix_notifications_tenant_id",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "ix_login_audit_logs_tenant_id",
                table: "login_audit_logs");

            migrationBuilder.DropIndex(
                name: "ix_loan_records_tenant_id",
                table: "loan_records");

            migrationBuilder.DropIndex(
                name: "ix_loan_emi_schedules_tenant_id",
                table: "loan_emi_schedules");

            migrationBuilder.DropIndex(
                name: "ix_leave_types_tenant_id",
                table: "leave_types");

            migrationBuilder.DropIndex(
                name: "ix_leave_requests_tenant_id",
                table: "leave_requests");

            migrationBuilder.DropIndex(
                name: "ix_leave_balances_tenant_id",
                table: "leave_balances");

            migrationBuilder.DropIndex(
                name: "ix_leave_approvals_tenant_id",
                table: "leave_approvals");

            migrationBuilder.DropIndex(
                name: "ix_job_postings_tenant_id",
                table: "job_postings");

            migrationBuilder.DropIndex(
                name: "ix_job_offers_tenant_id",
                table: "job_offers");

            migrationBuilder.DropIndex(
                name: "ix_interviews_tenant_id",
                table: "interviews");

            migrationBuilder.DropIndex(
                name: "ix_holidays_tenant_id",
                table: "holidays");

            migrationBuilder.DropIndex(
                name: "ix_helpdesk_tickets_tenant_id",
                table: "helpdesk_tickets");

            migrationBuilder.DropIndex(
                name: "ix_helpdesk_ticket_comments_tenant_id",
                table: "helpdesk_ticket_comments");

            migrationBuilder.DropIndex(
                name: "ix_goals_tenant_id",
                table: "goals");

            migrationBuilder.DropIndex(
                name: "ix_financial_years_tenant_id",
                table: "financial_years");

            migrationBuilder.DropIndex(
                name: "ix_field_visits_tenant_id",
                table: "field_visits");

            migrationBuilder.DropIndex(
                name: "ix_field_gps_pings_tenant_id",
                table: "field_gps_pings");

            migrationBuilder.DropIndex(
                name: "ix_expense_claims_tenant_id",
                table: "expense_claims");

            migrationBuilder.DropIndex(
                name: "ix_employees_company_id_employee_code",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "ix_employees_tenant_id",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "ix_employees_tenant_id_email",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "ix_employees_tenant_id_national_id",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "ix_employee_shift_assignments_tenant_id",
                table: "employee_shift_assignments");

            migrationBuilder.DropIndex(
                name: "ix_employee_salary_assignments_tenant_id",
                table: "employee_salary_assignments");

            migrationBuilder.DropIndex(
                name: "ix_employee_onboardings_tenant_id",
                table: "employee_onboardings");

            migrationBuilder.DropIndex(
                name: "ix_employee_employment_history_tenant_id",
                table: "employee_employment_history");

            migrationBuilder.DropIndex(
                name: "ix_employee_emergency_contacts_tenant_id",
                table: "employee_emergency_contacts");

            migrationBuilder.DropIndex(
                name: "ix_employee_bank_details_tenant_id",
                table: "employee_bank_details");

            migrationBuilder.DropIndex(
                name: "ix_documents_tenant_id",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "ix_designations_tenant_id",
                table: "designations");

            migrationBuilder.DropIndex(
                name: "ix_departments_tenant_id",
                table: "departments");

            migrationBuilder.DropIndex(
                name: "ix_companies_tenant_id",
                table: "companies");

            migrationBuilder.DropIndex(
                name: "ix_candidates_tenant_id",
                table: "candidates");

            migrationBuilder.DropIndex(
                name: "ix_branches_tenant_id",
                table: "branches");

            migrationBuilder.DropIndex(
                name: "ix_audit_logs_tenant_id",
                table: "audit_logs");

            migrationBuilder.DropIndex(
                name: "ix_attendance_records_tenant_id",
                table: "attendance_records");

            migrationBuilder.DropIndex(
                name: "ix_attendance_corrections_tenant_id",
                table: "attendance_corrections");

            migrationBuilder.DropIndex(
                name: "ix_assets_tenant_id",
                table: "assets");

            migrationBuilder.DropIndex(
                name: "ix_asset_assignments_tenant_id",
                table: "asset_assignments");

            migrationBuilder.DropIndex(
                name: "ix_appraisals_tenant_id",
                table: "appraisals");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "training_programs");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "training_enrollments");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "task_items");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "system_settings");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "shifts");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "salary_structures");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "salary_components");

            migrationBuilder.DropColumn(
                name: "is_platform_role",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "roles");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "policy_acknowledgments");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "payslips");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "payslip_items");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "payroll_runs");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "password_reset_tokens");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "overtime_requests");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "onboarding_checklists");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "notifications");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "login_audit_logs");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "loan_records");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "loan_emi_schedules");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "leave_types");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "leave_requests");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "leave_balances");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "leave_approvals");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "job_postings");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "job_offers");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "interviews");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "holidays");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "helpdesk_tickets");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "helpdesk_ticket_comments");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "goals");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "financial_years");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "field_visits");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "field_gps_pings");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "expense_claims");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "employee_shift_assignments");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "employee_salary_assignments");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "employee_onboardings");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "employee_employment_history");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "employee_emergency_contacts");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "employee_bank_details");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "designations");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "departments");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "companies");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "candidates");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "audit_logs");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "attendance_corrections");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "assets");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "asset_assignments");

            migrationBuilder.DropColumn(
                name: "tenant_id",
                table: "appraisals");

            migrationBuilder.CreateIndex(
                name: "ix_employees_email",
                table: "employees",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_employees_employee_code",
                table: "employees",
                column: "employee_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_employees_national_id",
                table: "employees",
                column: "national_id",
                unique: true);
        }
    }
}
