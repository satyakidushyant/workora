using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "email_templates",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    body = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_email_templates", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "outbound_emails",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_id = table.Column<int>(type: "integer", nullable: true),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    to_address = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    to_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    from_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    reply_to = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    subject = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    html_body = table.Column<string>(type: "text", nullable: false),
                    text_body = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    queued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    next_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    uuid = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbound_emails", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_email_templates_company_id_kind",
                table: "email_templates",
                columns: new[] { "company_id", "kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_email_templates_tenant_id",
                table: "email_templates",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_outbound_emails_company_id_queued_at",
                table: "outbound_emails",
                columns: new[] { "company_id", "queued_at" });

            migrationBuilder.CreateIndex(
                name: "ix_outbound_emails_status_next_attempt_at",
                table: "outbound_emails",
                columns: new[] { "status", "next_attempt_at" });

            migrationBuilder.CreateIndex(
                name: "ix_outbound_emails_tenant_id",
                table: "outbound_emails",
                column: "tenant_id");

            migrationBuilder.Sql("ALTER TABLE email_templates ADD CONSTRAINT fk_email_templates_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.AddTenantIsolation("email_templates");

            // Platform emails (a password reset outside any organization) have no tenant or company: like other tables with an optional
            // tenant, a tenant session may write such a row, and only system scope reads it.
            migrationBuilder.Sql("ALTER TABLE outbound_emails ADD CONSTRAINT fk_outbound_emails_company_id_same_tenant " +
                                 "FOREIGN KEY (tenant_id, company_id) REFERENCES companies (tenant_id, id);");
            migrationBuilder.Sql("""
                ALTER TABLE outbound_emails ENABLE ROW LEVEL SECURITY;
                DROP POLICY IF EXISTS tenant_isolation ON outbound_emails;
                CREATE POLICY tenant_isolation ON outbound_emails
                    USING (current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int)
                    WITH CHECK (tenant_id IS NULL OR current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTenantIsolation("outbound_emails");
            migrationBuilder.DropTenantIsolation("email_templates");

            migrationBuilder.DropTable(
                name: "email_templates");

            migrationBuilder.DropTable(
                name: "outbound_emails");
        }
    }
}
