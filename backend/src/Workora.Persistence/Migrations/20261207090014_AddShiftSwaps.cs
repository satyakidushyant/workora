using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddShiftSwaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "shift_swaps",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    requester_id = table.Column<int>(type: "integer", nullable: false),
                    colleague_id = table.Column<int>(type: "integer", nullable: false),
                    swap_date = table.Column<DateOnly>(type: "date", nullable: false),
                    requester_shift_id = table.Column<int>(type: "integer", nullable: false),
                    colleague_shift_id = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    colleague_answered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    colleague_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    decided_by_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    decision_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("pk_shift_swaps", x => x.id);
                    table.ForeignKey(
                        name: "fk_shift_swaps_employees_colleague_id",
                        column: x => x.colleague_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_shift_swaps_employees_requester_id",
                        column: x => x.requester_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_shift_swaps_shifts_colleague_shift_id",
                        column: x => x.colleague_shift_id,
                        principalTable: "shifts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_shift_swaps_shifts_requester_shift_id",
                        column: x => x.requester_shift_id,
                        principalTable: "shifts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_shift_swaps_colleague_id",
                table: "shift_swaps",
                column: "colleague_id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_swaps_colleague_shift_id",
                table: "shift_swaps",
                column: "colleague_shift_id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_swaps_company_id_status",
                table: "shift_swaps",
                columns: new[] { "company_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_shift_swaps_company_id_swap_date",
                table: "shift_swaps",
                columns: new[] { "company_id", "swap_date" });

            migrationBuilder.CreateIndex(
                name: "ix_shift_swaps_requester_id",
                table: "shift_swaps",
                column: "requester_id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_swaps_requester_shift_id",
                table: "shift_swaps",
                column: "requester_shift_id");

            migrationBuilder.CreateIndex(
                name: "ix_shift_swaps_tenant_id",
                table: "shift_swaps",
                column: "tenant_id");

            migrationBuilder.Sql("ALTER TABLE shift_swaps ADD CONSTRAINT fk_shift_swaps_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "shift_swaps");
        }
    }
}
