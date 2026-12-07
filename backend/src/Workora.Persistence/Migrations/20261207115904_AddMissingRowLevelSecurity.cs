using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Workora.Persistence.Migrations
{
    /// <summary>
    /// Row-level security for the tenant tables created after <c>AddTenantHardening</c> whose migrations did not add it (§5.5). The
    /// tenant query filters already kept tenants apart on these tables; this restores the database's own check.
    /// </summary>
    public partial class AddMissingRowLevelSecurity : Migration
    {
        private static readonly string[] Tables =
        {
            "asset_repairs", "employee_exit_items", "employee_exits", "leave_encashments", "payheads", "policy_versions",
            "salary_arrears", "salary_revisions", "saved_reports", "shift_swaps", "weekly_off_policies"
        };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var table in Tables) migrationBuilder.AddTenantIsolation(table);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in Tables) migrationBuilder.DropTenantIsolation(table);
        }
    }
}
