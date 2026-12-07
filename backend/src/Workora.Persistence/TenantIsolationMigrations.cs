using Microsoft.EntityFrameworkCore.Migrations;

namespace Workora.Persistence;

/// <summary>
/// Row-level security for tenant tables (TechnicalDocument §5.5). Every migration that creates a table with <c>tenant_id</c> calls
/// <see cref="AddTenantIsolation"/> for it; the architecture test <c>Every_tenant_table_gets_row_level_security</c> fails otherwise.
/// The policy is the one <c>AddTenantHardening</c> put on the tables that existed then: a row is visible and writable only in its
/// tenant's session (<c>app.tenant_id</c>) or with <c>app.bypass_rls = on</c> (system and platform scope).
/// </summary>
public static class TenantIsolationMigrations
{
    private const string TenantMatch =
        "(current_setting('app.bypass_rls', true) = 'on' OR tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::int)";

    /// <summary>Turns on row-level security for a table with a required <c>tenant_id</c> and adds the <c>tenant_isolation</c> policy.</summary>
    public static void AddTenantIsolation(this MigrationBuilder migrationBuilder, string table) =>
        migrationBuilder.Sql($"""
            ALTER TABLE {table} ENABLE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS tenant_isolation ON {table};
            CREATE POLICY tenant_isolation ON {table} USING {TenantMatch} WITH CHECK {TenantMatch};
            """);

    /// <summary>Removes what <see cref="AddTenantIsolation"/> added, for a migration's <c>Down</c>.</summary>
    public static void DropTenantIsolation(this MigrationBuilder migrationBuilder, string table) =>
        migrationBuilder.Sql($"""
            DROP POLICY IF EXISTS tenant_isolation ON {table};
            ALTER TABLE {table} DISABLE ROW LEVEL SECURITY;
            """);
}
