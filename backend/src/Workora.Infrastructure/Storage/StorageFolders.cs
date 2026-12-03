using System.Text.RegularExpressions;
using Workora.Application.Common.Interfaces;

namespace Workora.Infrastructure.Storage;

/// <summary>
/// Builds tenant-scoped storage folders (MultiTenancy_Architecture.md §10).
/// </summary>
public static partial class StorageFolders
{
    /// <summary>
    /// Returns <c>{root}/tenants/{tenantUuid}/companies/{companyUuid}/{module}/{yyyy}/{MM}</c> for a tenant scope
    /// (<c>companies/shared</c> without an active company) and <c>{root}/platform/{module}/{yyyy}/{MM}</c> otherwise.
    /// File names are random uuids, so the original name (which may hold personal data) is never part of the path.
    /// </summary>
    /// <param name="root">The configured root folder.</param>
    /// <param name="tenant">The tenant context.</param>
    /// <param name="module">The module name.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The folder path without a trailing slash.</returns>
    public static string For(string? root, ITenantContext tenant, string module, DateTimeOffset now)
    {
        var safeModule = SafeSegment().Replace(string.IsNullOrWhiteSpace(module) ? "general" : module.Trim().ToLowerInvariant(), "-");
        var prefix = string.IsNullOrWhiteSpace(root) ? string.Empty : root.Trim('/') + "/";
        var date = $"{now:yyyy}/{now:MM}";

        if (tenant.TenantUuid is { } tenantUuid)
        {
            var company = tenant.CompanyUuid is { } companyUuid ? companyUuid.ToString("N") : "shared";
            return $"{prefix}tenants/{tenantUuid:N}/companies/{company}/{safeModule}/{date}";
        }

        return $"{prefix}platform/{safeModule}/{date}";
    }

    [GeneratedRegex("[^a-z0-9_-]")]
    private static partial Regex SafeSegment();
}
