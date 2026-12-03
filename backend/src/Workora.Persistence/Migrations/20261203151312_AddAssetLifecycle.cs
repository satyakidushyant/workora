using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_asset_assignments_employees_employee_id",
                table: "asset_assignments");

            migrationBuilder.DropIndex(
                name: "ix_asset_assignments_employee_id",
                table: "asset_assignments");

            migrationBuilder.AddColumn<string>(
                name: "notes",
                table: "assets",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "assigned_by_user_id",
                table: "asset_assignments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "notes",
                table: "asset_assignments",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "returned_by_user_id",
                table: "asset_assignments",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_assets_company_id_status",
                table: "assets",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_asset_assignments_employee_id_returned_date",
                table: "asset_assignments",
                columns: new[] { "employee_id", "returned_date" });

            migrationBuilder.AddForeignKey(
                name: "fk_asset_assignments_employees_employee_id",
                table: "asset_assignments",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // MT-DB-03: the database rejects links to another tenant's company, asset or employee.
            migrationBuilder.Sql("ALTER TABLE assets ADD CONSTRAINT ak_assets_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE assets ADD CONSTRAINT fk_assets_company_id_same_tenant " +
                "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE asset_assignments ADD CONSTRAINT fk_asset_assignments_asset_id_same_tenant " +
                "FOREIGN KEY (tenant_id, asset_id) REFERENCES assets (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE asset_assignments ADD CONSTRAINT fk_asset_assignments_employee_id_same_tenant " +
                "FOREIGN KEY (tenant_id, employee_id) REFERENCES employees (tenant_id, id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE asset_assignments DROP CONSTRAINT IF EXISTS fk_asset_assignments_employee_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE asset_assignments DROP CONSTRAINT IF EXISTS fk_asset_assignments_asset_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE assets DROP CONSTRAINT IF EXISTS fk_assets_company_id_same_tenant;");
            migrationBuilder.Sql("ALTER TABLE assets DROP CONSTRAINT IF EXISTS ak_assets_tenant_id_id;");

            migrationBuilder.DropForeignKey(
                name: "fk_asset_assignments_employees_employee_id",
                table: "asset_assignments");

            migrationBuilder.DropIndex(
                name: "ix_assets_company_id_status",
                table: "assets");

            migrationBuilder.DropIndex(
                name: "ix_asset_assignments_employee_id_returned_date",
                table: "asset_assignments");

            migrationBuilder.DropColumn(
                name: "notes",
                table: "assets");

            migrationBuilder.DropColumn(
                name: "assigned_by_user_id",
                table: "asset_assignments");

            migrationBuilder.DropColumn(
                name: "notes",
                table: "asset_assignments");

            migrationBuilder.DropColumn(
                name: "returned_by_user_id",
                table: "asset_assignments");

            migrationBuilder.CreateIndex(
                name: "ix_asset_assignments_employee_id",
                table: "asset_assignments",
                column: "employee_id");

            migrationBuilder.AddForeignKey(
                name: "fk_asset_assignments_employees_employee_id",
                table: "asset_assignments",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
