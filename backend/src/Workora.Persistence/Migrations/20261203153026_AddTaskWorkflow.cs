using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_task_items_assigned_to_employee_id",
                table: "task_items");

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "task_items",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "created_by_employee_id",
                table: "task_items",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "created_by_name",
                table: "task_items",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "task_comments",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    task_item_id = table.Column<int>(type: "integer", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    author_user_id = table.Column<int>(type: "integer", nullable: true),
                    author_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    body = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_task_comments", x => x.id);
                    table.ForeignKey(
                        name: "fk_task_comments_task_items_task_item_id",
                        column: x => x.task_item_id,
                        principalTable: "task_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_task_items_assigned_to_employee_id_status",
                table: "task_items",
                columns: new[] { "assigned_to_employee_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_task_items_company_id_status",
                table: "task_items",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_task_items_created_by",
                table: "task_items",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_task_comments_task_item_id_created_at",
                table: "task_comments",
                columns: new[] { "task_item_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_task_comments_tenant_id",
                table: "task_comments",
                column: "tenant_id");

            // Name of the creator for existing tasks.
            migrationBuilder.Sql("UPDATE task_items t SET created_by_name = trim(e.first_name || ' ' || e.last_name) FROM employees e WHERE e.id = t.created_by_employee_id;");
            // Who gave existing tasks: the user linked to the creating employee (the app now records it on create).
            migrationBuilder.Sql("UPDATE task_items t SET created_by = u.uuid FROM users u " +
                "WHERE t.created_by IS NULL AND u.employee_id = t.created_by_employee_id AND u.tenant_id = t.tenant_id AND NOT u.is_deleted;");

            // MT-DB-03: the database rejects links to another tenant's company, employee or task.
            migrationBuilder.Sql("ALTER TABLE task_items ADD CONSTRAINT ak_task_items_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE task_items ADD CONSTRAINT fk_task_items_company_id_same_tenant " +
                "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE task_items ADD CONSTRAINT fk_task_items_assigned_to_employee_id_same_tenant " +
                "FOREIGN KEY (tenant_id, assigned_to_employee_id) REFERENCES employees (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE task_comments ADD CONSTRAINT fk_task_comments_task_item_id_same_tenant " +
                "FOREIGN KEY (tenant_id, task_item_id) REFERENCES task_items (tenant_id, id);");

            // §5.5 (L4): row-level security on the new table.
            migrationBuilder.Sql("""
                ALTER TABLE task_comments ENABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS tenant_isolation ON task_comments;
                CREATE POLICY tenant_isolation ON task_comments
                    USING (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int)
                    WITH CHECK (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE task_items DROP CONSTRAINT IF EXISTS fk_task_items_assigned_to_employee_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE task_items DROP CONSTRAINT IF EXISTS fk_task_items_company_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE task_comments DROP CONSTRAINT IF EXISTS fk_task_comments_task_item_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE task_items DROP CONSTRAINT IF EXISTS ak_task_items_tenant_id_id;");

            migrationBuilder.DropTable(
                name: "task_comments");

            migrationBuilder.DropIndex(
                name: "ix_task_items_assigned_to_employee_id_status",
                table: "task_items");

            migrationBuilder.DropIndex(
                name: "ix_task_items_company_id_status",
                table: "task_items");

            migrationBuilder.DropIndex(
                name: "ix_task_items_created_by",
                table: "task_items");

            migrationBuilder.DropColumn(
                name: "created_by_name",
                table: "task_items");

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "task_items",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "created_by_employee_id",
                table: "task_items",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_task_items_assigned_to_employee_id",
                table: "task_items",
                column: "assigned_to_employee_id");
        }
    }
}
