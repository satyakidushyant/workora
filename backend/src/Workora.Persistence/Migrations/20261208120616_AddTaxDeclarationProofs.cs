using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTaxDeclarationProofs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "proofs_closed_at",
                table: "tax_declarations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "proofs_closed_by_user_id",
                table: "tax_declarations",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "tax_declaration_proofs",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    tax_declaration_id = table.Column<int>(type: "integer", nullable: false),
                    section = table.Column<int>(type: "integer", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    file_key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    uploaded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    reviewer_comments = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reviewed_by_user_id = table.Column<int>(type: "integer", nullable: true),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tax_declaration_proofs", x => x.id);
                    table.ForeignKey(
                        name: "fk_tax_declaration_proofs_tax_declarations_tax_declaration_id",
                        column: x => x.tax_declaration_id,
                        principalTable: "tax_declarations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_tax_declaration_proofs_tax_declaration_id",
                table: "tax_declaration_proofs",
                column: "tax_declaration_id");

            migrationBuilder.CreateIndex(
                name: "ix_tax_declaration_proofs_tenant_id",
                table: "tax_declaration_proofs",
                column: "tenant_id");

            migrationBuilder.Sql("ALTER TABLE tax_declaration_proofs ADD CONSTRAINT fk_tax_declaration_proofs_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.AddTenantIsolation("tax_declaration_proofs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTenantIsolation("tax_declaration_proofs");

            migrationBuilder.DropTable(
                name: "tax_declaration_proofs");

            migrationBuilder.DropColumn(
                name: "proofs_closed_at",
                table: "tax_declarations");

            migrationBuilder.DropColumn(
                name: "proofs_closed_by_user_id",
                table: "tax_declarations");
        }
    }
}
