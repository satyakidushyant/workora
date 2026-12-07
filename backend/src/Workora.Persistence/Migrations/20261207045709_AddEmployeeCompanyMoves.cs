using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeCompanyMoves : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_employees_tenant_id_email",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "ix_employees_tenant_id_national_id",
                table: "employees");

            migrationBuilder.AddColumn<int>(
                name: "previous_employee_id",
                table: "employees",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_employees_previous_employee_id",
                table: "employees",
                column: "previous_employee_id",
                unique: true,
                filter: "previous_employee_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_employees_tenant_id_email",
                table: "employees",
                columns: new[] { "tenant_id", "email" },
                unique: true,
                filter: "employment_status NOT IN (4, 5) AND is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_employees_tenant_id_national_id",
                table: "employees",
                columns: new[] { "tenant_id", "national_id" },
                unique: true,
                filter: "employment_status NOT IN (4, 5) AND is_deleted = false");

            migrationBuilder.AddForeignKey(
                name: "fk_employees_employees_previous_employee_id",
                table: "employees",
                column: "previous_employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("ALTER TABLE employees ADD CONSTRAINT fk_employees_previous_employee_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, previous_employee_id) REFERENCES employees (tenant_id, id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE employees DROP CONSTRAINT IF EXISTS fk_employees_previous_employee_id_same_tenant;");

            migrationBuilder.DropForeignKey(
                name: "fk_employees_employees_previous_employee_id",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "ix_employees_previous_employee_id",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "ix_employees_tenant_id_email",
                table: "employees");

            migrationBuilder.DropIndex(
                name: "ix_employees_tenant_id_national_id",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "previous_employee_id",
                table: "employees");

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
        }
    }
}
