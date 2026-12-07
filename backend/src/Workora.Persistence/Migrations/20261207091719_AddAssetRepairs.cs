using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetRepairs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "asset_repairs",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    asset_id = table.Column<int>(type: "integer", nullable: false),
                    sent_date = table.Column<DateOnly>(type: "date", nullable: false),
                    issue = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    vendor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    returned_date = table.Column<DateOnly>(type: "date", nullable: true),
                    cost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    outcome = table.Column<int>(type: "integer", nullable: true),
                    return_notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    sent_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    closed_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_asset_repairs", x => x.id);
                    table.ForeignKey(
                        name: "fk_asset_repairs_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_asset_repairs_asset_id_returned_date",
                table: "asset_repairs",
                columns: new[] { "asset_id", "returned_date" });

            migrationBuilder.CreateIndex(
                name: "ix_asset_repairs_tenant_id",
                table: "asset_repairs",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_asset_repairs_tenant_id_sent_date",
                table: "asset_repairs",
                columns: new[] { "tenant_id", "sent_date" });

            // Assets already in repair get an open repair record, dated the day they last came back from an employee.
            migrationBuilder.Sql(@"
INSERT INTO asset_repairs (asset_id, sent_date, issue, uuid, is_active, tenant_id)
SELECT a.id,
       COALESCE(last.returned_date, CURRENT_DATE),
       LEFT(COALESCE(NULLIF(TRIM(last.return_condition), ''), 'In repair before repairs were logged'), 500),
       gen_random_uuid(), TRUE, a.tenant_id
FROM assets a
LEFT JOIN LATERAL (
    SELECT x.returned_date, x.return_condition FROM asset_assignments x
    WHERE x.asset_id = a.id AND x.returned_date IS NOT NULL
    ORDER BY x.returned_date DESC, x.id DESC LIMIT 1) last ON TRUE
WHERE a.status = 3;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "asset_repairs");
        }
    }
}
