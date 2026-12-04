using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditTrail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Keeps any existing sign-in rows within the new column lengths.
            migrationBuilder.Sql("UPDATE login_audit_logs SET user_agent = left(user_agent, 500), ip_address = left(ip_address, 50), details = left(details, 200);");

            migrationBuilder.AlterColumn<string>(
                name: "user_agent",
                table: "login_audit_logs",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "ip_address",
                table: "login_audit_logs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "details",
                table: "login_audit_logs",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "user_id",
                table: "login_audit_logs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "audit_logs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "via_support",
                table: "audit_logs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Support access entries were all made by platform support.
            migrationBuilder.Sql("UPDATE audit_logs SET via_support = true WHERE action IN ('SupportAccess', 'SupportWrite');");

            migrationBuilder.CreateIndex(
                name: "ix_login_audit_logs_tenant_id_created_at",
                table: "login_audit_logs",
                columns: new[] { "tenant_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_tenant_id_entity_name_entity_id",
                table: "audit_logs",
                columns: new[] { "tenant_id", "entity_name", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_tenant_id_timestamp",
                table: "audit_logs",
                columns: new[] { "tenant_id", "timestamp" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_login_audit_logs_tenant_id_created_at",
                table: "login_audit_logs");

            migrationBuilder.DropIndex(
                name: "ix_audit_logs_tenant_id_entity_name_entity_id",
                table: "audit_logs");

            migrationBuilder.DropIndex(
                name: "ix_audit_logs_tenant_id_timestamp",
                table: "audit_logs");

            migrationBuilder.DropColumn(
                name: "user_id",
                table: "login_audit_logs");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "audit_logs");

            migrationBuilder.DropColumn(
                name: "via_support",
                table: "audit_logs");

            migrationBuilder.AlterColumn<string>(
                name: "user_agent",
                table: "login_audit_logs",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "ip_address",
                table: "login_audit_logs",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "details",
                table: "login_audit_logs",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);
        }
    }
}
