using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <summary>
    /// Sign-in sessions on refresh tokens (FR-03.6): <c>session_uuid</c> and <c>session_started_at</c> are carried over
    /// on every rotation. Existing rows are backfilled from their own <c>uuid</c> and <c>created_at</c>. The table keeps
    /// its row-level security policy; <c>Down</c> drops the index and the two columns.
    /// </summary>
    public partial class AddRefreshTokenSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "session_started_at",
                table: "refresh_tokens",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<Guid>(
                name: "session_uuid",
                table: "refresh_tokens",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Existing tokens: each one counts as its own session, started when it was issued (FR-03.6).
            migrationBuilder.Sql("UPDATE refresh_tokens SET session_uuid = uuid, session_started_at = created_at;");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_session_uuid",
                table: "refresh_tokens",
                column: "session_uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_refresh_tokens_session_uuid",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "session_started_at",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "session_uuid",
                table: "refresh_tokens");
        }
    }
}
