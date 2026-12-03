using System.Data.Common;
using System.Globalization;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Workora.Persistence.Interceptors;

/// <summary>
/// Hands the request's tenant to PostgreSQL row-level security (MultiTenancy_Architecture.md §5.5, layer L4).
/// Every time EF Core opens a connection it sets the session variables <c>app.tenant_id</c> and <c>app.bypass_rls</c>
/// from the context's tenant scope, so a pooled connection never keeps another request's tenant.
/// <list type="bullet">
/// <item>Tenant scope (tenant user or support mode): <c>app.tenant_id</c> = the tenant, no bypass.</item>
/// <item>System or platform scope (filters bypassed): <c>app.bypass_rls = on</c>.</item>
/// <item>No tenant and no bypass (anonymous): neither, so policies match no tenant row (fail closed).</item>
/// </list>
/// Registered only when <c>Database:EnableRowLevelSecurity</c> is true; the policies only bind roles that do not own
/// the tables (see <c>backend/scripts/rls/create_app_role.sql</c>).
/// </summary>
public sealed class TenantConnectionInterceptor : DbConnectionInterceptor
{
    private const string Sql = "SELECT set_config('app.tenant_id', @tenant_id, false), set_config('app.bypass_rls', @bypass_rls, false)";

    /// <inheritdoc />
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = CreateCommand(connection, eventData);
        command.ExecuteNonQuery();
    }

    /// <inheritdoc />
    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        await using var command = CreateCommand(connection, eventData);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Returns the session values for a context: tenant id text (empty for none) and the bypass flag.</summary>
    internal static (string TenantId, string Bypass) SessionValues(AppDbContext? context)
    {
        if (context is null)
        {
            return (string.Empty, "off");
        }

        var bypass = context.BypassTenantFilter;
        var tenantId = !bypass && context.CurrentTenantId is { } id ? id.ToString(CultureInfo.InvariantCulture) : string.Empty;
        return (tenantId, bypass ? "on" : "off");
    }

    private static DbCommand CreateCommand(DbConnection connection, ConnectionEndEventData eventData)
    {
        var (tenantId, bypass) = SessionValues(eventData.Context as AppDbContext);
        var command = connection.CreateCommand();
        command.CommandText = Sql;
        AddParameter(command, "tenant_id", tenantId);
        AddParameter(command, "bypass_rls", bypass);
        return command;
    }

    private static void AddParameter(DbCommand command, string name, string value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
