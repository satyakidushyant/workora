using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHelpdeskWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_helpdesk_ticket_comments_users_user_id",
                table: "helpdesk_ticket_comments");

            migrationBuilder.DropForeignKey(
                name: "fk_helpdesk_tickets_employees_assigned_to_employee_id",
                table: "helpdesk_tickets");

            migrationBuilder.DropIndex(
                name: "ix_helpdesk_tickets_assigned_to_employee_id",
                table: "helpdesk_tickets");

            migrationBuilder.DropIndex(
                name: "ix_helpdesk_ticket_comments_ticket_id",
                table: "helpdesk_ticket_comments");

            migrationBuilder.DropIndex(
                name: "ix_helpdesk_ticket_comments_user_id",
                table: "helpdesk_ticket_comments");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "closed_at",
                table: "helpdesk_tickets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "kind",
                table: "helpdesk_ticket_comments",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "author_user_id",
                table: "helpdesk_ticket_comments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "author_name",
                table: "helpdesk_ticket_comments",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            // Existing comments keep their author and become replies, or internal notes when they were internal.
            migrationBuilder.Sql("UPDATE helpdesk_ticket_comments c SET author_user_id = c.user_id, " +
                "kind = CASE WHEN c.is_internal_only THEN 2 ELSE 1 END, " +
                "author_name = left(trim(coalesce(u.first_name, '') || ' ' || coalesce(u.last_name, '')), 150) " +
                "FROM users u WHERE u.id = c.user_id;");
            // Closed tickets: the last change is the best record of when.
            migrationBuilder.Sql("UPDATE helpdesk_tickets SET closed_at = coalesce(updated_at, created_at) WHERE status = 5;");

            migrationBuilder.RenameColumn(
                name: "comment_text",
                table: "helpdesk_ticket_comments",
                newName: "body");

            migrationBuilder.DropColumn(
                name: "user_id",
                table: "helpdesk_ticket_comments");

            migrationBuilder.DropColumn(
                name: "attachment_url",
                table: "helpdesk_ticket_comments");

            migrationBuilder.DropColumn(
                name: "is_internal_only",
                table: "helpdesk_ticket_comments");

            migrationBuilder.CreateIndex(
                name: "ix_helpdesk_tickets_assigned_to_employee_id_status",
                table: "helpdesk_tickets",
                columns: new[] { "assigned_to_employee_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_helpdesk_tickets_company_id_status",
                table: "helpdesk_tickets",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_helpdesk_ticket_comments_ticket_id_created_at",
                table: "helpdesk_ticket_comments",
                columns: new[] { "ticket_id", "created_at" });

            migrationBuilder.AddForeignKey(
                name: "fk_helpdesk_tickets_employees_assigned_to_employee_id",
                table: "helpdesk_tickets",
                column: "assigned_to_employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // MT-DB-03: the database rejects links to another tenant's company, employee or ticket.
            migrationBuilder.Sql("ALTER TABLE helpdesk_tickets ADD CONSTRAINT ak_helpdesk_tickets_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE helpdesk_tickets ADD CONSTRAINT fk_helpdesk_tickets_company_id_same_tenant " +
                "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE helpdesk_tickets ADD CONSTRAINT fk_helpdesk_tickets_raised_by_employee_id_same_tenant " +
                "FOREIGN KEY (tenant_id, raised_by_employee_id) REFERENCES employees (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE helpdesk_tickets ADD CONSTRAINT fk_helpdesk_tickets_assigned_to_employee_id_same_tenant " +
                "FOREIGN KEY (tenant_id, assigned_to_employee_id) REFERENCES employees (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE helpdesk_ticket_comments ADD CONSTRAINT fk_helpdesk_ticket_comments_ticket_id_same_tenant " +
                "FOREIGN KEY (tenant_id, ticket_id) REFERENCES helpdesk_tickets (tenant_id, id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE helpdesk_ticket_comments DROP CONSTRAINT IF EXISTS fk_helpdesk_ticket_comments_ticket_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE helpdesk_tickets DROP CONSTRAINT IF EXISTS fk_helpdesk_tickets_assigned_to_employee_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE helpdesk_tickets DROP CONSTRAINT IF EXISTS fk_helpdesk_tickets_raised_by_employee_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE helpdesk_tickets DROP CONSTRAINT IF EXISTS fk_helpdesk_tickets_company_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE helpdesk_tickets DROP CONSTRAINT IF EXISTS ak_helpdesk_tickets_tenant_id_id;");

            migrationBuilder.DropForeignKey(
                name: "fk_helpdesk_tickets_employees_assigned_to_employee_id",
                table: "helpdesk_tickets");

            migrationBuilder.DropIndex(
                name: "ix_helpdesk_tickets_assigned_to_employee_id_status",
                table: "helpdesk_tickets");

            migrationBuilder.DropIndex(
                name: "ix_helpdesk_tickets_company_id_status",
                table: "helpdesk_tickets");

            migrationBuilder.DropIndex(
                name: "ix_helpdesk_ticket_comments_ticket_id_created_at",
                table: "helpdesk_ticket_comments");

            migrationBuilder.AddColumn<int>(
                name: "user_id",
                table: "helpdesk_ticket_comments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "attachment_url",
                table: "helpdesk_ticket_comments",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_internal_only",
                table: "helpdesk_ticket_comments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Activity lines have no place in the old table; replies and notes keep their author.
            migrationBuilder.Sql("DELETE FROM helpdesk_ticket_comments WHERE kind = 3 OR author_user_id IS NULL;");
            migrationBuilder.Sql("UPDATE helpdesk_ticket_comments SET user_id = author_user_id, is_internal_only = (kind = 2);");
            migrationBuilder.Sql("ALTER TABLE helpdesk_ticket_comments ALTER COLUMN user_id SET NOT NULL;");

            migrationBuilder.RenameColumn(
                name: "body",
                table: "helpdesk_ticket_comments",
                newName: "comment_text");

            migrationBuilder.DropColumn(
                name: "closed_at",
                table: "helpdesk_tickets");

            migrationBuilder.DropColumn(
                name: "kind",
                table: "helpdesk_ticket_comments");

            migrationBuilder.DropColumn(
                name: "author_name",
                table: "helpdesk_ticket_comments");

            migrationBuilder.DropColumn(
                name: "author_user_id",
                table: "helpdesk_ticket_comments");

            migrationBuilder.CreateIndex(
                name: "ix_helpdesk_tickets_assigned_to_employee_id",
                table: "helpdesk_tickets",
                column: "assigned_to_employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_helpdesk_ticket_comments_ticket_id",
                table: "helpdesk_ticket_comments",
                column: "ticket_id");

            migrationBuilder.CreateIndex(
                name: "ix_helpdesk_ticket_comments_user_id",
                table: "helpdesk_ticket_comments",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_helpdesk_ticket_comments_users_user_id",
                table: "helpdesk_ticket_comments",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_helpdesk_tickets_employees_assigned_to_employee_id",
                table: "helpdesk_tickets",
                column: "assigned_to_employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
