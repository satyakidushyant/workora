using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQrPoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "check_in_qr_point_id",
                table: "attendance_records",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "check_out_qr_point_id",
                table: "attendance_records",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "qr_points",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    branch_id = table.Column<int>(type: "integer", nullable: true),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    key_prefix = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    key_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    key_issued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    key_version = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("pk_qr_points", x => x.id);
                    table.ForeignKey(
                        name: "fk_qr_points_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_qr_points_companies_company_id",
                        column: x => x.company_id,
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_attendance_records_check_in_qr_point_id",
                table: "attendance_records",
                column: "check_in_qr_point_id");

            migrationBuilder.CreateIndex(
                name: "ix_attendance_records_check_out_qr_point_id",
                table: "attendance_records",
                column: "check_out_qr_point_id");

            migrationBuilder.CreateIndex(
                name: "ix_qr_points_branch_id",
                table: "qr_points",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "ix_qr_points_company_id_name",
                table: "qr_points",
                columns: new[] { "company_id", "name" },
                unique: true,
                filter: "is_deleted = false");

            migrationBuilder.CreateIndex(
                name: "ix_qr_points_key_prefix",
                table: "qr_points",
                column: "key_prefix",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_qr_points_tenant_id",
                table: "qr_points",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_qr_points_uuid",
                table: "qr_points",
                column: "uuid",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_attendance_records_qr_points_check_in_qr_point_id",
                table: "attendance_records",
                column: "check_in_qr_point_id",
                principalTable: "qr_points",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_attendance_records_qr_points_check_out_qr_point_id",
                table: "attendance_records",
                column: "check_out_qr_point_id",
                principalTable: "qr_points",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // A point and the records scanned at it stay inside one organization: composite keys let the database refuse a link to
            // another organization's company, branch or point.
            migrationBuilder.Sql("ALTER TABLE qr_points ADD CONSTRAINT ak_qr_points_tenant_id_id UNIQUE (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE qr_points ADD CONSTRAINT fk_qr_points_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE qr_points ADD CONSTRAINT fk_qr_points_branch_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, branch_id) REFERENCES branches (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE attendance_records ADD CONSTRAINT fk_attendance_records_check_in_qr_point_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, check_in_qr_point_id) REFERENCES qr_points (tenant_id, id);");
            migrationBuilder.Sql("ALTER TABLE attendance_records ADD CONSTRAINT fk_attendance_records_check_out_qr_point_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, check_out_qr_point_id) REFERENCES qr_points (tenant_id, id);");
            migrationBuilder.AddTenantIsolation("qr_points");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTenantIsolation("qr_points");
            foreach (var (table, constraint) in new[]
            {
                ("attendance_records", "fk_attendance_records_check_out_qr_point_id_same_tenant"),
                ("attendance_records", "fk_attendance_records_check_in_qr_point_id_same_tenant"),
                ("qr_points", "fk_qr_points_branch_id_same_tenant"),
                ("qr_points", "fk_qr_points_company_id_same_tenant"),
                ("qr_points", "ak_qr_points_tenant_id_id")
            })
            {
                migrationBuilder.Sql($"ALTER TABLE {table} DROP CONSTRAINT IF EXISTS {constraint};");
            }

            migrationBuilder.DropForeignKey(
                name: "fk_attendance_records_qr_points_check_in_qr_point_id",
                table: "attendance_records");

            migrationBuilder.DropForeignKey(
                name: "fk_attendance_records_qr_points_check_out_qr_point_id",
                table: "attendance_records");

            migrationBuilder.DropTable(
                name: "qr_points");

            migrationBuilder.DropIndex(
                name: "ix_attendance_records_check_in_qr_point_id",
                table: "attendance_records");

            migrationBuilder.DropIndex(
                name: "ix_attendance_records_check_out_qr_point_id",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_in_qr_point_id",
                table: "attendance_records");

            migrationBuilder.DropColumn(
                name: "check_out_qr_point_id",
                table: "attendance_records");
        }
    }
}
