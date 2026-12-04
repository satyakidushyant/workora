using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeExits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "employee_exits",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    employee_id = table.Column<int>(type: "integer", nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    requested_last_day = table.Column<DateOnly>(type: "date", nullable: false),
                    last_working_day = table.Column<DateOnly>(type: "date", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    submitted_by_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    accepted_by_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    hr_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    closed_by_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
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
                    table.PrimaryKey("pk_employee_exits", x => x.id);
                    table.ForeignKey(
                        name: "fk_employee_exits_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_exit_items",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    employee_exit_id = table.Column<int>(type: "integer", nullable: false),
                    area = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    is_done = table.Column<bool>(type: "boolean", nullable: false),
                    done_by_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    done_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_employee_exit_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_employee_exit_items_employee_exits_employee_exit_id",
                        column: x => x.employee_exit_id,
                        principalTable: "employee_exits",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_employee_exit_items_employee_exit_id",
                table: "employee_exit_items",
                column: "employee_exit_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_exit_items_tenant_id",
                table: "employee_exit_items",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_exits_company_id_status",
                table: "employee_exits",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_employee_exits_employee_id_open",
                table: "employee_exits",
                column: "employee_id",
                unique: true,
                filter: "status IN (1, 2) AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_employee_exits_tenant_id",
                table: "employee_exits",
                column: "tenant_id");

            migrationBuilder.Sql("ALTER TABLE employee_exits ADD CONSTRAINT fk_employee_exits_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "employee_exit_items");

            migrationBuilder.DropTable(
                name: "employee_exits");
        }
    }
}
