using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPayheads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "payheads",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false),
                    category = table.Column<int>(type: "integer", nullable: false),
                    calculation_type = table.Column<int>(type: "integer", nullable: false),
                    default_value = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    is_taxable = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.PrimaryKey("pk_payheads", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_payheads_company_id_code",
                table: "payheads",
                columns: new[] { "company_id", "code" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_payheads_tenant_id",
                table: "payheads",
                column: "tenant_id");

            migrationBuilder.Sql("ALTER TABLE payheads ADD CONSTRAINT fk_payheads_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");

            // Every company already there gets the usual payheads (PayheadDefaults), as new companies do at provisioning.
            migrationBuilder.Sql(@"
INSERT INTO payheads (tenant_id, company_id, code, name, type, category, calculation_type, default_value, is_taxable,
                      uuid, is_active, created_at, is_deleted)
SELECT c.tenant_id, c.id, d.code, d.name, d.type, d.category, d.calculation_type, d.default_value, d.is_taxable,
       gen_random_uuid(), true, now(), false
FROM companies c
CROSS JOIN (VALUES
    ('HRA', 'House rent allowance', 1, 1, 2, 40.00, true),
    ('CONVEYANCE', 'Conveyance allowance', 1, 1, 1, 1600.00, true),
    ('MEDICAL', 'Medical allowance', 1, 1, 1, 1250.00, true),
    ('SPECIAL', 'Special allowance', 1, 1, 1, 0.00, true),
    ('BONUS', 'Bonus', 1, 2, 1, 0.00, true),
    ('LTA', 'Leave travel allowance', 1, 3, 1, 0.00, false),
    ('PF', 'Provident fund', 2, 4, 2, 12.00, false),
    ('ESI', 'Employee state insurance', 2, 4, 3, 0.75, false),
    ('PT', 'Professional tax', 2, 4, 1, 200.00, false),
    ('TDS', 'Income tax (TDS)', 2, 4, 1, 0.00, false)
) AS d(code, name, type, category, calculation_type, default_value, is_taxable)
WHERE c.is_deleted = false;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE payheads DROP CONSTRAINT IF EXISTS fk_payheads_company_id_same_tenant;");

            migrationBuilder.DropTable(
                name: "payheads");
        }
    }
}
