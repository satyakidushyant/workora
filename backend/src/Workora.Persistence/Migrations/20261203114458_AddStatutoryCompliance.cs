using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStatutoryCompliance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "esic_number",
                table: "employees",
                type: "character varying(17)",
                maxLength: 17,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pan",
                table: "employees",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "uan",
                table: "employees",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "tax_declarations",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    employee_id = table.Column<int>(type: "integer", nullable: false),
                    financial_year_start = table.Column<int>(type: "integer", nullable: false),
                    regime = table.Column<int>(type: "integer", nullable: false),
                    section80c = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    section80d = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    rent_paid_annual = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    home_loan_interest = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    other_deductions = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    reviewer_comments = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reviewed_by_user_id = table.Column<int>(type: "integer", nullable: true),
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
                    table.PrimaryKey("pk_tax_declarations", x => x.id);
                    table.ForeignKey(
                        name: "fk_tax_declarations_employees_employee_id",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_tax_declarations_company_id_financial_year_start_status",
                table: "tax_declarations",
                columns: new[] { "company_id", "financial_year_start", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_tax_declarations_employee_id_financial_year_start",
                table: "tax_declarations",
                columns: new[] { "employee_id", "financial_year_start" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tax_declarations_tenant_id",
                table: "tax_declarations",
                column: "tenant_id");

            // Same rules as AddTenantHardening: the database rejects links to another tenant's rows, and
            // row-level security hides other tenants' declarations from the application role.
            migrationBuilder.Sql("ALTER TABLE tax_declarations ADD CONSTRAINT fk_tax_declarations_employee_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, employee_id) REFERENCES employees (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE tax_declarations ADD CONSTRAINT fk_tax_declarations_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("""
                ALTER TABLE tax_declarations ENABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS tenant_isolation ON tax_declarations;
                CREATE POLICY tenant_isolation ON tax_declarations
                    USING (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int)
                    WITH CHECK (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tax_declarations");

            migrationBuilder.DropColumn(
                name: "esic_number",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "pan",
                table: "employees");

            migrationBuilder.DropColumn(
                name: "uan",
                table: "employees");
        }
    }
}
