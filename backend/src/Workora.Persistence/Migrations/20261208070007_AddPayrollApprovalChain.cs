using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollApprovalChain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "approval_round",
                table: "payroll_runs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "payroll_approval_levels",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    level = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    role_id = table.Column<int>(type: "integer", nullable: false),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payroll_approval_levels", x => x.id);
                    table.ForeignKey(
                        name: "fk_payroll_approval_levels_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payroll_run_approvals",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    payroll_run_id = table.Column<int>(type: "integer", nullable: false),
                    round = table.Column<int>(type: "integer", nullable: false),
                    action = table.Column<int>(type: "integer", nullable: false),
                    level = table.Column<int>(type: "integer", nullable: false),
                    level_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    role_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    acted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payroll_run_approvals", x => x.id);
                    table.ForeignKey(
                        name: "fk_payroll_run_approvals_payroll_runs_payroll_run_id",
                        column: x => x.payroll_run_id,
                        principalTable: "payroll_runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_payroll_run_approvals_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_payroll_approval_levels_company_id_level",
                table: "payroll_approval_levels",
                columns: new[] { "company_id", "level" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payroll_approval_levels_role_id",
                table: "payroll_approval_levels",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_payroll_approval_levels_tenant_id",
                table: "payroll_approval_levels",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_payroll_run_approvals_payroll_run_id_round",
                table: "payroll_run_approvals",
                columns: new[] { "payroll_run_id", "round" });

            migrationBuilder.CreateIndex(
                name: "ix_payroll_run_approvals_tenant_id",
                table: "payroll_run_approvals",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_payroll_run_approvals_user_id",
                table: "payroll_run_approvals",
                column: "user_id");

            migrationBuilder.Sql("ALTER TABLE payroll_approval_levels ADD CONSTRAINT fk_payroll_approval_levels_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.AddTenantIsolation("payroll_approval_levels");

            migrationBuilder.Sql("ALTER TABLE payroll_run_approvals ADD CONSTRAINT fk_payroll_run_approvals_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.AddTenantIsolation("payroll_run_approvals");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTenantIsolation("payroll_run_approvals");
            migrationBuilder.DropTenantIsolation("payroll_approval_levels");

            migrationBuilder.DropTable(
                name: "payroll_approval_levels");

            migrationBuilder.DropTable(
                name: "payroll_run_approvals");

            migrationBuilder.DropColumn(
                name: "approval_round",
                table: "payroll_runs");
        }
    }
}
