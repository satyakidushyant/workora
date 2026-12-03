namespace Workora.Application.Common.Tenancy;

/// <summary>
/// Permission codes that control platform support mode.
/// </summary>
public static class TenancyPermissions
{
    public const string Support = "superadmin.tenant.support";
    public const string SupportWrite = "superadmin.tenant.write";
    public const string SupportSensitive = "superadmin.tenant.sensitive";
}
