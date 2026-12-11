using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddShiftRosters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "shift_rosters",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    cycle_days = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("pk_shift_rosters", x => x.id);
                    table.ForeignKey(
                        name: "fk_shift_rosters_companies_company_id",
                        column: x => x.company_id,
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_rosters",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    employee_id = table.Column<int>(type: "integer", nullable: false),
                    shift_roster_id = table.Column<int>(type: "integer", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_day_index = table.Column<int>(type: "integer", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    filled_until = table.Column<DateOnly>(type: "date", nullable: false),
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
                    table.PrimaryKey("pk_employee_rosters", x => x.id);
                    table.ForeignKey(
                        name: "fk_employee_rosters_companies_company_id",
                        column: x => x.company_id,
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_employee_rosters_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_employee_rosters_shift_rosters_shift_roster_id",
                        column: x => x.shift_roster_id,
                        principalTable: "shift_rosters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "shift_roster_days",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    shift_roster_id = table.Column<int>(type: "integer", nullable: false),
                    day_index = table.Column<int>(type: "integer", nullable: false),
                    shift_id = table.Column<int>(type: "integer", nullable: true),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shift_roster_days", x => x.id);
                    table.ForeignKey(
                        name: "fk_shift_roster_days_shift_rosters_shift_roster_id",
                        column: x => x.shift_roster_id,
                        principalTable: "shift_rosters",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_shift_roster_days_shifts_shift_id",
                        column: x => x.shift_id,
                        principalTable: "shifts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_employee_rosters_company_id_employee_id",
                table: "employee_rosters",
                columns: new[] { "company_id", "employee_id" });

            migrationBuilder.CreateIndex(
                name: "ix_employee_rosters_company_id_shift_roster_id",
                table: "employee_rosters",
                columns: new[] { "company_id", "shift_roster_id" });

            migrationBuilder.CreateIndex(
                name: "ix_employee_rosters_employee_id",
                table: "employee_rosters",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_rosters_is_active_filled_until",
                table: "employee_rosters",
                columns: new[] { "is_active", "filled_until" });

            migrationBuilder.CreateIndex(
                name: "ix_employee_rosters_shift_roster_id",
                table: "employee_rosters",
                column: "shift_roster_id");

            migrationBuilder.CreateIndex(
                name: "ix_employee_rosters_tenant_id",
                table: "employee_rosters",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_roster_days_shift_id",
                table: "shift_roster_days",
                column: "shift_id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_roster_days_shift_roster_id_day_index",
                table: "shift_roster_days",
                columns: new[] { "shift_roster_id", "day_index" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_shift_roster_days_tenant_id",
                table: "shift_roster_days",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_rosters_company_id_name",
                table: "shift_rosters",
                columns: new[] { "company_id", "name" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_shift_rosters_tenant_id",
                table: "shift_rosters",
                column: "tenant_id");

            // A roster, its days and the employees on it stay inside one organization: composite keys let the database refuse a link
            // to another organization's company, employee, shift or roster.
            migrationBuilder.Sql("ALTER TABLE shifts ADD CONSTRAINT ak_shifts_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE shift_rosters ADD CONSTRAINT ak_shift_rosters_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE shift_rosters ADD CONSTRAINT fk_shift_rosters_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE shift_roster_days ADD CONSTRAINT fk_shift_roster_days_shift_roster_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, shift_roster_id) REFERENCES shift_rosters (tenant_id, id) ON DELETE CASCADE;");
            migrationBuilder.Sql("ALTER TABLE shift_roster_days ADD CONSTRAINT fk_shift_roster_days_shift_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, shift_id) REFERENCES shifts (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE employee_rosters ADD CONSTRAINT fk_employee_rosters_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE employee_rosters ADD CONSTRAINT fk_employee_rosters_employee_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, employee_id) REFERENCES employees (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE employee_rosters ADD CONSTRAINT fk_employee_rosters_shift_roster_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, shift_roster_id) REFERENCES shift_rosters (tenant_id, id);");
            migrationBuilder.AddTenantIsolation("shift_rosters");
            migrationBuilder.AddTenantIsolation("shift_roster_days");
            migrationBuilder.AddTenantIsolation("employee_rosters");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTenantIsolation("employee_rosters");
            migrationBuilder.DropTenantIsolation("shift_roster_days");
            migrationBuilder.DropTenantIsolation("shift_rosters");
            foreach (var (table, constraint) in new[]
            {
                ("employee_rosters", "fk_employee_rosters_shift_roster_id_same_tenant"),
                ("employee_rosters", "fk_employee_rosters_employee_id_same_tenant"),
                ("employee_rosters", "fk_employee_rosters_company_id_same_tenant"),
                ("shift_roster_days", "fk_shift_roster_days_shift_id_same_tenant"),
                ("shift_roster_days", "fk_shift_roster_days_shift_roster_id_same_tenant"),
                ("shift_rosters", "fk_shift_rosters_company_id_same_tenant"),
                ("shift_rosters", "ak_shift_rosters_tenant_id_id"),
                ("shifts", "ak_shifts_tenant_id_id")
            })
            {
                migrationBuilder.Sql($"ALTER TABLE {table} DROP CONSTRAINT IF EXISTS {constraint};");
            }

            migrationBuilder.DropTable(
                name: "employee_rosters");

            migrationBuilder.DropTable(
                name: "shift_roster_days");

            migrationBuilder.DropTable(
                name: "shift_rosters");
        }
    }
}
