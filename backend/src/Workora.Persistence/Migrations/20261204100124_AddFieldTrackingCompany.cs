using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFieldTrackingCompany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_field_visits_employee_id",
                table: "field_visits");

            migrationBuilder.DropIndex(
                name: "ix_field_gps_pings_employee_id",
                table: "field_gps_pings");

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "field_visits",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<int>(
                name: "battery_percentage",
                table: "field_gps_pings",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<decimal>(
                name: "accuracy_meters",
                table: "field_gps_pings",
                type: "numeric(8,2)",
                precision: 8,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(6,2)",
                oldPrecision: 6,
                oldScale: 2);

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "field_gps_pings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Existing visits and locations belong to their employee's company.
            migrationBuilder.Sql("UPDATE field_visits v SET company_id = e.company_id FROM employees e WHERE e.id = v.employee_id;");
            migrationBuilder.Sql("UPDATE field_gps_pings p SET company_id = e.company_id FROM employees e WHERE e.id = p.employee_id;");
            migrationBuilder.Sql("UPDATE field_gps_pings SET battery_percentage = NULL WHERE battery_percentage NOT BETWEEN 0 AND 100;");

            migrationBuilder.CreateIndex(
                name: "ix_field_visits_company_id_check_in_time",
                table: "field_visits",
                columns: new[] { "company_id", "check_in_time" });

            migrationBuilder.CreateIndex(
                name: "ix_field_visits_employee_id_check_in_time",
                table: "field_visits",
                columns: new[] { "employee_id", "check_in_time" });

            migrationBuilder.CreateIndex(
                name: "ix_field_gps_pings_company_id_recorded_at",
                table: "field_gps_pings",
                columns: new[] { "company_id", "recorded_at" });

            migrationBuilder.CreateIndex(
                name: "ix_field_gps_pings_employee_id_recorded_at",
                table: "field_gps_pings",
                columns: new[] { "employee_id", "recorded_at" });

            migrationBuilder.Sql("ALTER TABLE field_visits ADD CONSTRAINT fk_field_visits_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE field_gps_pings ADD CONSTRAINT fk_field_gps_pings_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE field_visits DROP CONSTRAINT IF EXISTS fk_field_visits_company_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE field_gps_pings DROP CONSTRAINT IF EXISTS fk_field_gps_pings_company_id_same_tenant;");
            migrationBuilder.Sql("UPDATE field_gps_pings SET battery_percentage = 0 WHERE battery_percentage IS NULL;");
            migrationBuilder.Sql("UPDATE field_gps_pings SET accuracy_meters = LEAST(accuracy_meters, 9999.99);");

            migrationBuilder.DropIndex(
                name: "ix_field_visits_company_id_check_in_time",
                table: "field_visits");

            migrationBuilder.DropIndex(
                name: "ix_field_visits_employee_id_check_in_time",
                table: "field_visits");

            migrationBuilder.DropIndex(
                name: "ix_field_gps_pings_company_id_recorded_at",
                table: "field_gps_pings");

            migrationBuilder.DropIndex(
                name: "ix_field_gps_pings_employee_id_recorded_at",
                table: "field_gps_pings");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "field_visits");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "field_gps_pings");

            migrationBuilder.AlterColumn<int>(
                name: "battery_percentage",
                table: "field_gps_pings",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "accuracy_meters",
                table: "field_gps_pings",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(8,2)",
                oldPrecision: 8,
                oldScale: 2);

            migrationBuilder.CreateIndex(
                name: "ix_field_visits_employee_id",
                table: "field_visits",
                column: "employee_id");

            migrationBuilder.CreateIndex(
                name: "ix_field_gps_pings_employee_id",
                table: "field_gps_pings",
                column: "employee_id");
        }
    }
}
