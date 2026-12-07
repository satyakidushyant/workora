using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWeeklyOffPolicies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "weekly_off_policy_id",
                table: "branches",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "weekly_off_policies",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    days = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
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
                    table.PrimaryKey("pk_weekly_off_policies", x => x.id);
                    table.ForeignKey(
                        name: "fk_weekly_off_policies_companies_company_id",
                        column: x => x.company_id,
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_branches_weekly_off_policy_id",
                table: "branches",
                column: "weekly_off_policy_id");

            migrationBuilder.CreateIndex(
                name: "ix_weekly_off_policies_company_id_name",
                table: "weekly_off_policies",
                columns: new[] { "company_id", "name" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_weekly_off_policies_tenant_id",
                table: "weekly_off_policies",
                column: "tenant_id");

            migrationBuilder.AddForeignKey(
                name: "fk_branches_weekly_off_policy_weekly_off_policy_id",
                table: "branches",
                column: "weekly_off_policy_id",
                principalTable: "weekly_off_policies",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.Sql("ALTER TABLE weekly_off_policies ADD CONSTRAINT ak_weekly_off_policies_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE weekly_off_policies ADD CONSTRAINT fk_weekly_off_policies_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE branches ADD CONSTRAINT fk_branches_weekly_off_policy_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, weekly_off_policy_id) REFERENCES weekly_off_policies (tenant_id, id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE branches DROP CONSTRAINT IF EXISTS fk_branches_weekly_off_policy_id_same_tenant;");

            migrationBuilder.DropForeignKey(
                name: "fk_branches_weekly_off_policy_weekly_off_policy_id",
                table: "branches");

            migrationBuilder.DropTable(
                name: "weekly_off_policies");

            migrationBuilder.DropIndex(
                name: "ix_branches_weekly_off_policy_id",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "weekly_off_policy_id",
                table: "branches");
        }
    }
}
