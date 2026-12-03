using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyAccessAndTenantScopedIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_roles_name",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_helpdesk_tickets_ticket_number",
                table: "helpdesk_tickets");

            migrationBuilder.DropIndex(
                name: "ix_companies_code",
                table: "companies");

            migrationBuilder.CreateTable(
                name: "user_company_access",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_company_access", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_company_access_companies_company_id",
                        column: x => x.company_id,
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_company_access_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_roles_tenant_id_name",
                table: "roles",
                columns: new[] { "tenant_id", "name" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_helpdesk_tickets_company_id_ticket_number",
                table: "helpdesk_tickets",
                columns: new[] { "company_id", "ticket_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_companies_tenant_id_code",
                table: "companies",
                columns: new[] { "tenant_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_company_access_company_id",
                table: "user_company_access",
                column: "company_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_company_access_tenant_id",
                table: "user_company_access",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_company_access_user_id_company_id",
                table: "user_company_access",
                columns: new[] { "user_id", "company_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_company_access_user_id_default",
                table: "user_company_access",
                column: "user_id",
                unique: true,
                filter: "is_default");

            migrationBuilder.CreateIndex(
                name: "ix_user_company_access_uuid",
                table: "user_company_access",
                column: "uuid",
                unique: true);

            // Company access for existing tenant users (MultiTenancy_Architecture.md §6.3):
            // a user linked to an employee gets that employee's company; any other tenant user keeps
            // every company of the tenant, as before this migration. The lowest company id is the
            // default unless the employee's company is known.
            migrationBuilder.Sql("""
                INSERT INTO user_company_access (tenant_id, user_id, company_id, is_default, uuid, is_active)
                SELECT u.tenant_id,
                       u.id,
                       c.id,
                       c.id = coalesce(emp.company_id, first_company.id),
                       gen_random_uuid(),
                       true
                FROM users u
                LEFT JOIN LATERAL (
                    SELECT e.company_id
                    FROM employees e
                    WHERE (e.user_id = u.id OR e.id = u.employee_id) AND NOT e.is_deleted
                    ORDER BY e.is_active DESC, e.id
                    LIMIT 1
                ) emp ON true
                JOIN LATERAL (
                    SELECT min(c2.id) AS id
                    FROM companies c2
                    WHERE c2.tenant_id = u.tenant_id AND NOT c2.is_deleted
                ) first_company ON true
                JOIN companies c
                  ON c.tenant_id = u.tenant_id
                 AND NOT c.is_deleted
                 AND (emp.company_id IS NULL OR c.id = emp.company_id)
                WHERE u.tenant_id IS NOT NULL
                  AND NOT u.is_deleted
                ON CONFLICT DO NOTHING;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_company_access");

            migrationBuilder.DropIndex(
                name: "ix_roles_tenant_id_name",
                table: "roles");

            migrationBuilder.DropIndex(
                name: "ix_helpdesk_tickets_company_id_ticket_number",
                table: "helpdesk_tickets");

            migrationBuilder.DropIndex(
                name: "ix_companies_tenant_id_code",
                table: "companies");

            migrationBuilder.CreateIndex(
                name: "ix_roles_name",
                table: "roles",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_helpdesk_tickets_ticket_number",
                table: "helpdesk_tickets",
                column: "ticket_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_companies_code",
                table: "companies",
                column: "code",
                unique: true);
        }
    }
}
